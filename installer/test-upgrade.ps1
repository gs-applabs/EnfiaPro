# Windows CI only. Installs two exact source builds in an isolated directory and
# verifies a same-version replacement and explicit reinstall of the prior package.
# This is NOT a test of automatic rollback after a failing installer.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BaselineSetup,
    [Parameter(Mandatory)][string]$CandidateSetup,
    [Parameter(Mandatory)][string]$BaselinePayload,
    [Parameter(Mandatory)][string]$CandidatePayload,
    [Parameter(Mandatory)][string]$EvidenceDirectory
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows') {
    throw 'This destructive installation acceptance test is only for a disposable Windows CI runner.'
}
$root = Join-Path $env:RUNNER_TEMP ("enfia-install-" + [guid]::NewGuid().ToString('N'))
$install = Join-Path $root 'app'
New-Item -ItemType Directory -Path $root,$EvidenceDirectory -Force | Out-Null
$profile = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'EnfiaPro'
$profileExisted = Test-Path -LiteralPath $profile
New-Item -ItemType Directory -Path $profile -Force | Out-Null
$sentinel = Join-Path $profile ("ci-preserve-" + [guid]::NewGuid().ToString('N') + ".txt")
$sentinelValue = [guid]::NewGuid().ToString('N')
[IO.File]::WriteAllText($sentinel,$sentinelValue)
$results = [System.Collections.Generic.List[object]]::new()

function Assert-SetupHash([string]$Path) {
    $expected = ((Get-Content -LiteralPath "$Path.sha256" -Raw).Trim() -split '\s+')[0]
    if ($expected -notmatch '^[A-Fa-f0-9]{64}$' -or (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $expected) {
        throw "Invalid installer hash: $Path"
    }
}

function Assert-Payload([string]$Expected) {
    $names = @('EnfiaPro.exe','EnfiaPro.dll','EnfiaPro.runtimeconfig.json','Opsis.UI.Wpf.dll')
    foreach ($name in $names) {
        $source = Join-Path $Expected $name
        $actual = Join-Path $install $name
        if (!(Test-Path -LiteralPath $actual -PathType Leaf) -or
            (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $actual -Algorithm SHA256).Hash) {
            throw "Installed payload mismatch: $name"
        }
    }
    if (!(Test-Path -LiteralPath $sentinel -PathType Leaf) -or [IO.File]::ReadAllText($sentinel) -ne $sentinelValue) {
        throw 'User data sentinel changed during installation.'
    }
}

function Install-Package([string]$Setup,[string]$Payload,[string]$Phase) {
    $log = Join-Path $EvidenceDirectory "$Phase.log"
    $arguments = @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-',"/DIR=""$install""","/LOG=""$log""")
    $process = Start-Process -FilePath $Setup -ArgumentList $arguments -PassThru
    if (!$process.WaitForExit(300000)) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        throw "Installer timed out: $Phase"
    }
    if ($process.ExitCode -ne 0) { throw "Installer $Phase exited $($process.ExitCode)" }
    Assert-Payload $Payload
    $results.Add([pscustomobject]@{ phase=$Phase; exitCode=$process.ExitCode; setupSha256=(Get-FileHash -LiteralPath $Setup -Algorithm SHA256).Hash; installedDllSha256=(Get-FileHash -LiteralPath (Join-Path $install 'EnfiaPro.dll') -Algorithm SHA256).Hash; userDataPreserved=$true })
}
try {
    Assert-SetupHash $BaselineSetup
    Assert-SetupHash $CandidateSetup
    $oldHash = (Get-FileHash -LiteralPath (Join-Path $BaselinePayload 'EnfiaPro.dll') -Algorithm SHA256).Hash
    $newHash = (Get-FileHash -LiteralPath (Join-Path $CandidatePayload 'EnfiaPro.dll') -Algorithm SHA256).Hash
    if ($oldHash -eq $newHash) { throw 'Baseline and candidate binaries are identical; no replacement can be certified.' }
    Install-Package $BaselineSetup $BaselinePayload '01-baseline'
    Install-Package $CandidateSetup $CandidatePayload '02-candidate'
    Install-Package $BaselineSetup $BaselinePayload '03-explicit-reinstall'
    Write-Host 'PASS: baseline, candidate replacement, explicit prior-package reinstall; user sentinel preserved.'
} finally {
    ConvertTo-Json -InputObject @($results.ToArray()) -Depth 4 | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'acceptance.json') -Encoding utf8
    $uninstaller = Get-ChildItem -LiteralPath $install -Filter 'unins*.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($uninstaller) {
        $p = Start-Process -FilePath $uninstaller.FullName -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -PassThru
        if (!$p.WaitForExit(120000)) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
    }
    Remove-Item -LiteralPath $sentinel -Force -ErrorAction SilentlyContinue
    if (!$profileExisted -and !(Get-ChildItem -LiteralPath $profile -Force -ErrorAction SilentlyContinue)) {
        Remove-Item -LiteralPath $profile -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
