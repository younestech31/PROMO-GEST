#!/usr/bin/env pwsh
# Behavioural tests for scripts/check-backup-freshness.ps1.
# Synthetic artefacts with correct and incorrect sidecars prove the exit codes that
# the scheduled monitoring task depends on.

[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$checkScript = Join-Path $scriptRoot "check-backup-freshness.ps1"
$workRoot = Join-Path ([IO.Path]::GetTempPath()) ("promogest-freshness-test-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $workRoot -ErrorAction Stop | Out-Null

$script:checks = 0
$script:failures = 0

function Write-Result {
    param([bool]$Passed, [string]$Name)
    $script:checks++
    if ($Passed) {
        Write-Host "ok $($script:checks) - $Name"
    }
    else {
        Write-Host "not ok $($script:checks) - $Name"
        $script:failures++
    }
}

function New-Artifact {
    param([string]$Directory, [string]$Name, [int]$AgeDays = 0)

    New-Item -ItemType Directory -Force -Path $Directory | Out-Null
    $path = Join-Path $Directory $Name
    "backup payload $Name" | Set-Content -LiteralPath $path
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $Name" | Set-Content -LiteralPath ($path + ".sha256")
    if ($AgeDays -gt 0) {
        (Get-Item -LiteralPath $path).LastWriteTimeUtc = (Get-Date).ToUniversalTime().AddDays(-$AgeDays)
    }
    return $path
}

function Invoke-Check {
    param([hashtable]$Environment, [string[]]$Arguments)

    $previous = @{}
    foreach ($key in $Environment.Keys) {
        $previous[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $Environment[$key])
    }
    try {
        $output = & pwsh -NoProfile -File $checkScript @Arguments 2>&1 | Out-String
        return [PSCustomObject]@{ ExitCode = $LASTEXITCODE; Output = $output }
    }
    finally {
        foreach ($key in $Environment.Keys) {
            [Environment]::SetEnvironmentVariable($key, $previous[$key])
        }
        $global:LASTEXITCODE = 0
    }
}

try {
    $freshRoot = Join-Path $workRoot "fresh-root"
    $freshOffsite = Join-Path $workRoot "fresh-offsite"
    New-Artifact -Directory $freshRoot -Name "promogest_backup_20261120_220000.tar.gz.cms" | Out-Null
    New-Artifact -Directory $freshOffsite -Name "promogest_backup_20261120_220000.tar.gz.cms" | Out-Null

    $pass = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $freshRoot, "-OffsiteDir", $freshOffsite)
    Write-Result -Passed ($pass.ExitCode -eq 0) -Name "a fresh local and offsite artefact passes"

    $localOnly = Invoke-Check -Environment @{} -Arguments @(
        "-BackupRoot", $freshRoot, "-MinOffsiteCopies", "0")
    Write-Result -Passed ($localOnly.ExitCode -eq 0) -Name "a local-only deployment is allowed when no offsite copy is required"

    $missingOffsite = Invoke-Check -Environment @{} -Arguments @(
        "-BackupRoot", $freshRoot, "-MinOffsiteCopies", "1")
    Write-Result `
        -Passed ($missingOffsite.ExitCode -ne 0 -and $missingOffsite.Output -match "offsite copies are required") `
        -Name "a missing offsite copy fails when one is required"

    $missingRootCheck = Invoke-Check -Environment @{} -Arguments @(
        "-BackupRoot", (Join-Path $workRoot "does-not-exist-root"), "-MinOffsiteCopies", "0")
    Write-Result `
        -Passed ($missingRootCheck.ExitCode -ne 0 -and $missingRootCheck.Output -match "Backup root does not exist") `
        -Name "a non-existent backup root is rejected"

    $missingConfiguredOffsite = Invoke-Check -Environment @{} -Arguments @(
        "-BackupRoot", $freshRoot, "-OffsiteDir", (Join-Path $workRoot "does-not-exist-offsite"))
    Write-Result `
        -Passed ($missingConfiguredOffsite.ExitCode -ne 0 -and $missingConfiguredOffsite.Output -match "Offsite directory does not exist") `
        -Name "a non-existent configured offsite directory is rejected"

    $emptyOffsite = Join-Path $workRoot "empty-offsite"
    New-Item -ItemType Directory -Path $emptyOffsite | Out-Null
    $emptyOffsiteCheck = Invoke-Check -Environment @{} -Arguments @(
        "-BackupRoot", $freshRoot, "-OffsiteDir", $emptyOffsite)
    Write-Result `
        -Passed ($emptyOffsiteCheck.ExitCode -ne 0 -and $emptyOffsiteCheck.Output -match "No PROMO GEST backup artefact") `
        -Name "an empty offsite directory is rejected"

    $staleRoot = Join-Path $workRoot "stale-root"
    New-Artifact -Directory $staleRoot -Name "promogest_backup_20261101_220000.tar.gz.cms" -AgeDays 3 | Out-Null
    $stale = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $staleRoot, "-OffsiteDir", $freshOffsite)
    Write-Result -Passed ($stale.ExitCode -ne 0 -and $stale.Output -match "Local backup is stale") -Name "a stale local artefact fails the freshness window"

    $staleOffsite = Join-Path $workRoot "stale-offsite"
    New-Artifact -Directory $staleOffsite -Name "promogest_backup_20261101_220000.tar.gz.cms" -AgeDays 3 | Out-Null
    $staleOffsiteCheck = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $freshRoot, "-OffsiteDir", $staleOffsite)
    Write-Result -Passed ($staleOffsiteCheck.ExitCode -ne 0 -and $staleOffsiteCheck.Output -match "Offsite backup is stale") -Name "a stale offsite artefact fails even when local backup is fresh"

    $corruptRoot = Join-Path $workRoot "corrupt-root"
    $corruptPath = New-Artifact -Directory $corruptRoot -Name "promogest_backup_20261120_220000.tar.gz.cms"
    Add-Content -LiteralPath $corruptPath -Value "tampered"
    $corrupt = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $corruptRoot, "-OffsiteDir", $freshOffsite)
    Write-Result `
        -Passed ($corrupt.ExitCode -ne 0 -and $corrupt.Output -match "Local artifact failed SHA-256 verification") `
        -Name "a tampered local artefact fails sidecar verification"

    $corruptOffsite = Join-Path $workRoot "corrupt-offsite"
    $corruptOffsitePath = New-Artifact -Directory $corruptOffsite -Name "promogest_backup_20261120_220000.tar.gz.cms"
    Add-Content -LiteralPath $corruptOffsitePath -Value "tampered"
    $corruptOffsiteCheck = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $freshRoot, "-OffsiteDir", $corruptOffsite)
    Write-Result `
        -Passed ($corruptOffsiteCheck.ExitCode -ne 0 -and $corruptOffsiteCheck.Output -match "Offsite artifact failed SHA-256 verification") `
        -Name "a tampered offsite artefact fails sidecar verification"

    $malformedSidecarRoot = Join-Path $workRoot "malformed-sidecar-root"
    $malformedArtifact = New-Artifact -Directory $malformedSidecarRoot -Name "promogest_backup_20261120_220000.tar.gz.cms"
    "not-a-valid-sha256-line" | Set-Content -LiteralPath ($malformedArtifact + ".sha256")
    $malformedSidecar = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $malformedSidecarRoot, "-MinOffsiteCopies", "0")
    Write-Result `
        -Passed ($malformedSidecar.ExitCode -ne 0 -and $malformedSidecar.Output -match "sidecar is malformed") `
        -Name "a malformed sidecar is rejected"

    $mismatchSidecarRoot = Join-Path $workRoot "mismatch-sidecar-root"
    $mismatchArtifact = New-Artifact -Directory $mismatchSidecarRoot -Name "promogest_backup_20261120_220000.tar.gz.cms"
    $actualHash = (Get-FileHash -LiteralPath $mismatchArtifact -Algorithm SHA256).Hash.ToLowerInvariant()
    "$actualHash  promogest_backup_other_file.tar.gz.cms" | Set-Content -LiteralPath ($mismatchArtifact + ".sha256")
    $mismatchSidecar = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $mismatchSidecarRoot, "-MinOffsiteCopies", "0")
    Write-Result `
        -Passed ($mismatchSidecar.ExitCode -ne 0 -and $mismatchSidecar.Output -match "sidecar describes") `
        -Name "a sidecar referencing a different filename is rejected"

    $noSidecarRoot = Join-Path $workRoot "no-sidecar-root"
    $noSidecarPath = New-Artifact -Directory $noSidecarRoot -Name "promogest_backup_20261120_220000.tar.gz.cms"
    Remove-Item -LiteralPath ($noSidecarPath + ".sha256") -Force
    $noSidecar = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $noSidecarRoot, "-OffsiteDir", $noSidecarRoot)
    Write-Result -Passed ($noSidecar.ExitCode -ne 0 -and $noSidecar.Output -match "no SHA-256 sidecar") `
        -Name "an artefact without a sidecar is rejected"

    $emptyRoot = Join-Path $workRoot "empty-root"
    New-Item -ItemType Directory -Path $emptyRoot | Out-Null
    $empty = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $emptyRoot, "-MinOffsiteCopies", "0")
    Write-Result -Passed ($empty.ExitCode -ne 0 -and $empty.Output -match "No PROMO GEST backup artefact") `
        -Name "an empty backup root is rejected"

    $badWindow = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $freshRoot, "-MaxAgeHours", "0")
    Write-Result -Passed ($badWindow.ExitCode -ne 0 -and $badWindow.Output -match "MaxAgeHours must be between") `
        -Name "an out-of-range low freshness window is rejected"

    $highWindow = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $freshRoot, "-MaxAgeHours", "721")
    Write-Result -Passed ($highWindow.ExitCode -ne 0 -and $highWindow.Output -match "MaxAgeHours must be between") `
        -Name "an out-of-range high freshness window is rejected"

    $highCopies = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $freshRoot, "-MinOffsiteCopies", "31")
    Write-Result -Passed ($highCopies.ExitCode -ne 0 -and $highCopies.Output -match "MinOffsiteCopies must be between") `
        -Name "an out-of-range offsite copy threshold is rejected"

    $mixedRoot = Join-Path $workRoot "mixed-root"
    New-Artifact -Directory $mixedRoot -Name "promogest_backup_20261101_220000.tar.gz" -AgeDays 5 | Out-Null
    New-Artifact -Directory $mixedRoot -Name "promogest_backup_20261120_221500.tar.gz" | Out-Null
    $mixed = Invoke-Check -Environment @{} -Arguments @("-BackupRoot", $mixedRoot, "-MinOffsiteCopies", "0")
    Write-Result -Passed ($mixed.ExitCode -eq 0) -Name "the newest artefact decides freshness, not an older retained one"

    if ($script:failures -gt 0) {
        throw "FAILED: $($script:failures) of $($script:checks) backup freshness checks failed."
    }

    Write-Host "All $($script:checks) backup freshness checks passed."
}
catch {
    Write-Host "::error title=Backup freshness contract::$($_.Exception.GetType().Name): $($_.Exception.Message)"
    throw
}
finally {
    if (Test-Path -LiteralPath $workRoot) {
        Remove-Item -LiteralPath $workRoot -Recurse -Force -ErrorAction Continue
    }
}

exit 0
