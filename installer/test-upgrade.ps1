# Windows CI only. Installs two exact source builds in an isolated directory and
# verifies a failed upgrade (rolled back automatically), a version-changing upgrade and
# an explicit reinstall of the prior package.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BaselineSetup,
    [Parameter(Mandatory)][string]$CandidateSetup,
    [Parameter(Mandatory)][string]$BaselinePayload,
    [Parameter(Mandatory)][string]$CandidatePayload,
    [Parameter(Mandatory)][string]$EvidenceDirectory,
    [Parameter(Mandatory)][version]$BaselineVersion,
    [Parameter(Mandatory)][version]$CandidateVersion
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
$uninstallKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{B6E2C1D4-5A7F-4C3E-9D21-7E4A8F0C1B35}_is1'

function Assert-SetupHash([string]$Path) {
    $expected = ((Get-Content -LiteralPath "$Path.sha256" -Raw).Trim() -split '\s+')[0]
    if ($expected -notmatch '^[A-Fa-f0-9]{64}$' -or (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $expected) {
        throw "Invalid installer hash: $Path"
    }
}

function Assert-Payload([string]$Expected,[version]$Version) {
    $names = @(Get-ChildItem -LiteralPath $Expected -Recurse -File | ForEach-Object { [IO.Path]::GetRelativePath($Expected,$_.FullName) })
    if ($names.Count -lt 4) { throw 'Incomplete expected payload.' }
    foreach ($name in $names) {
        $source = Join-Path $Expected $name
        $actual = Join-Path $install $name
        if (!(Test-Path -LiteralPath $actual -PathType Leaf) -or
            (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $actual -Algorithm SHA256).Hash) {
            throw "Installed payload mismatch: $name"
        }
    }
    $actualVersion = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $install 'EnfiaPro.dll')).Version
    if ($actualVersion.ToString(3) -ne $Version.ToString(3)) { throw "Installed assembly version mismatch: $actualVersion / $Version" }
    $registered = Get-ItemProperty -LiteralPath $uninstallKey -ErrorAction Stop
    if ([version]$registered.DisplayVersion -ne $Version) { throw "Registered version mismatch: $($registered.DisplayVersion) / $Version" }
    if (!(Test-Path -LiteralPath $sentinel -PathType Leaf) -or [IO.File]::ReadAllText($sentinel) -ne $sentinelValue) {
        throw 'User data sentinel changed during installation.'
    }
}

function Install-Package([string]$Setup,[string]$Payload,[string]$Phase,[version]$Version,[switch]$Repair) {
    $log = Join-Path $EvidenceDirectory "$Phase.log"
    $arguments = @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-',"/DIR=""$install""","/LOG=""$log""")
    if ($Repair) { $arguments += '/REPAIR=1' }
    $process = Start-Process -FilePath $Setup -ArgumentList $arguments -PassThru
    if (!$process.WaitForExit(300000)) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        throw "Installer timed out: $Phase"
    }
    if ($process.ExitCode -ne 0) { throw "Installer $Phase exited $($process.ExitCode)" }
    Assert-Payload $Payload $Version
    if ($Repair -and !(Select-String -LiteralPath $log -SimpleMatch 'ENFIA_REPAIR_MATCHED_REGISTRATION' -Quiet)) { throw 'Explicit repair gate not reached' }
    $results.Add([pscustomobject]@{ phase=$Phase; version=$Version.ToString(); exitCode=$process.ExitCode; setupSha256=(Get-FileHash -LiteralPath $Setup -Algorithm SHA256).Hash; installedDllSha256=(Get-FileHash -LiteralPath (Join-Path $install 'EnfiaPro.dll') -Algorithm SHA256).Hash; userDataPreserved=$true })
}
# Failure injection without any test hook in the installer: a file installed after the main
# binaries is held open, so the upgrade aborts with some files already replaced.
function Test-FailedUpgrade([string]$Setup,[string]$Payload,[version]$Version) {
    $log = Join-Path $EvidenceDirectory '02-failed-upgrade.log'
    $arguments = @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/NOCLOSEAPPLICATIONS',"/DIR=""$install""","/LOG=""$log""")
    $lock = [IO.File]::Open((Join-Path $install 'Opsis.UI.Wpf.dll'), 'Open', 'Read', 'Read')
    try {
        $process = Start-Process -FilePath $Setup -ArgumentList $arguments -PassThru
        if (!$process.WaitForExit(300000)) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            throw 'Installer timed out: 02-failed-upgrade'
        }
    } finally { $lock.Dispose() }
    if ($process.ExitCode -eq 0) { throw 'The injected failure did not fail the upgrade.' }
    if (!(Select-String -LiteralPath $log -SimpleMatch 'Rollback: restored EnfiaPro.dll' -Quiet)) {
        throw 'The upgrade failed before replacing files, or rollback did not run.'
    }
    Assert-Payload $Payload $Version
    if (Test-Path -LiteralPath "$install.rollback") { throw 'Rollback staging was left behind after a complete restore.' }
    $results.Add([pscustomobject]@{ phase='02-failed-upgrade'; version=$Version.ToString(); exitCode=$process.ExitCode; setupSha256=(Get-FileHash -LiteralPath $Setup -Algorithm SHA256).Hash; installedDllSha256=(Get-FileHash -LiteralPath (Join-Path $install 'EnfiaPro.dll') -Algorithm SHA256).Hash; userDataPreserved=$true })
}

try {
    if ($BaselineVersion -ge $CandidateVersion) { throw 'Acceptance requires a strictly older baseline version.' }
    Assert-SetupHash $BaselineSetup
    Assert-SetupHash $CandidateSetup
    $oldHash = (Get-FileHash -LiteralPath (Join-Path $BaselinePayload 'EnfiaPro.dll') -Algorithm SHA256).Hash
    $newHash = (Get-FileHash -LiteralPath (Join-Path $CandidatePayload 'EnfiaPro.dll') -Algorithm SHA256).Hash
    if ($oldHash -eq $newHash) { throw 'Baseline and candidate binaries are identical; no replacement can be certified.' }
    Install-Package $BaselineSetup $BaselinePayload '01-baseline' $BaselineVersion
    Test-FailedUpgrade $CandidateSetup $BaselinePayload $BaselineVersion
    Install-Package $CandidateSetup $CandidatePayload '03-version-upgrade' $CandidateVersion
    # Explicit repair cannot be used for a version change or an alternate target.
    foreach ($case in @(@{name='repair-wrong-version';setup=$CandidateSetup;dir=(Join-Path $root 'wrong-target')},
                        @{name='repair-older-registration';setup=$BaselineSetup;dir=$install})) {
        # The older baseline installer predates /REPAIR; only exercise the candidate
        # mismatch against the wrong target here; the older registration case follows downgrade.
        if ($case.setup -ne $CandidateSetup) { continue }
        $log = Join-Path $EvidenceDirectory ($case.name + '.log')
        $p = Start-Process -FilePath $case.setup -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/REPAIR=1',"/DIR=""$($case.dir)""","/LOG=""$log""") -PassThru
        $null = $p.Handle
        if (!$p.WaitForExit(300000)) { Stop-Process -Id $p.Id -Force; throw 'Repair refusal timeout' }
        if ($p.ExitCode -eq 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'ENFIA_REPAIR_REGISTRATION_MISMATCH' -Quiet)) { throw 'Wrong-target repair not refused' }
        Assert-Payload $CandidatePayload $CandidateVersion
    }
    # Corrupt only disposable installed application bytes, never user data.
    [IO.File]::WriteAllText((Join-Path $install 'EnfiaPro.dll'),'damaged CI payload')
    Install-Package $CandidateSetup $CandidatePayload '04-same-version-repair' $CandidateVersion -Repair
    Install-Package $CandidateSetup $CandidatePayload '05-repeat-repair' $CandidateVersion -Repair
    Install-Package $BaselineSetup $BaselinePayload '06-explicit-reinstall' $BaselineVersion
    $log = Join-Path $EvidenceDirectory '07-repair-version-mismatch.log'
    $p = Start-Process -FilePath $CandidateSetup -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/REPAIR=1',"/DIR=""$install""","/LOG=""$log""") -PassThru
    $null = $p.Handle
    if (!$p.WaitForExit(300000)) { Stop-Process -Id $p.Id -Force; throw 'Repair version refusal timeout' }
    if ($p.ExitCode -eq 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'ENFIA_REPAIR_REGISTRATION_MISMATCH' -Quiet)) { throw 'Version-changing repair not refused' }
    Assert-Payload $BaselinePayload $BaselineVersion
    Write-Host 'PASS: failed-upgrade rollback, version-changing upgrade and explicit prior-package reinstall; full expected payload, registry version and user sentinel verified.'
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
