#!/usr/bin/env pwsh
# Exercise the real Windows Task Scheduler engine on an ephemeral CI runner.
# Synthetic files are created beneath RUNNER_TEMP only; no customer installation is touched.

[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$registerScript = Join-Path $scriptRoot "register-backup-freshness-task.ps1"
$checkScript = Join-Path $scriptRoot "check-backup-freshness.ps1"
$taskName = "PromoGestBackupFreshnessMonitor"
$tempRoot = if (-not [string]::IsNullOrWhiteSpace($env:RUNNER_TEMP)) { $env:RUNNER_TEMP } else { [IO.Path]::GetTempPath() }
$workRoot = Join-Path $tempRoot ("promogest live scheduler " + [Guid]::NewGuid().ToString("N"))
$backupRoot = Join-Path $workRoot "primary backups"
$offsiteRoot = Join-Path $workRoot "offsite backups"
$wrapperPath = Join-Path $workRoot "run-freshness-as-system.ps1"
$identityPath = Join-Path $workRoot "executed-identity.txt"
$registrationAttempted = $false
$script:checks = 0

function Assert-Check {
    param(
        [Parameter(Mandatory = $true)][bool]$Passed,
        [Parameter(Mandatory = $true)][string]$Name
    )

    $script:checks++
    if (-not $Passed) {
        throw "FAILED check $($script:checks): $Name"
    }
    Write-Host "ok $($script:checks) - $Name"
}

function New-SyntheticBackup {
    param(
        [Parameter(Mandatory = $true)][string]$Directory,
        [Parameter(Mandatory = $true)][string]$Name
    )

    $path = Join-Path $Directory $Name
    [IO.File]::WriteAllText($path, "synthetic PROMO GEST backup payload")
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText(($path + ".sha256"), "$hash  $Name", [Text.Encoding]::ASCII)
    return $path
}

function Wait-ForTaskReady {
    param([int]$TimeoutSeconds = 45)

    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        $task = Get-ScheduledTask -TaskName $taskName -ErrorAction Stop
        if ([string]$task.State -eq "Ready") {
            return
        }
        Start-Sleep -Seconds 1
    }
    throw "Scheduled task did not return to Ready within $TimeoutSeconds seconds."
}

function Invoke-ScheduledMonitor {
    param([int]$TimeoutSeconds = 45)

    Wait-ForTaskReady -TimeoutSeconds $TimeoutSeconds
    $before = (Get-ScheduledTaskInfo -TaskName $taskName -ErrorAction Stop).LastRunTime
    # Avoid LastRunTime's one-second timestamp granularity.
    Start-Sleep -Seconds 2
    Start-ScheduledTask -TaskName $taskName -ErrorAction Stop

    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        $task = Get-ScheduledTask -TaskName $taskName -ErrorAction Stop
        $info = Get-ScheduledTaskInfo -TaskName $taskName -ErrorAction Stop
        if ([string]$task.State -eq "Ready" -and $info.LastRunTime -gt $before) {
            return $info
        }
        Start-Sleep -Seconds 1
    }
    throw "Scheduled task did not complete a new run within $TimeoutSeconds seconds."
}

try {
    $schedulerService = Get-Service -Name "Schedule" -ErrorAction Stop
    Assert-Check ($schedulerService.Status -eq "Running") "Windows Task Scheduler service is running"

    $existing = Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
    if ($null -ne $existing) {
        throw "Refusing to overwrite an existing $taskName task on this runner."
    }

    New-Item -ItemType Directory -Force -Path $backupRoot, $offsiteRoot | Out-Null
    $localArtifact = New-SyntheticBackup -Directory $backupRoot -Name "promogest_backup_ci.tar.gz"
    $offsiteArtifact = New-SyntheticBackup -Directory $offsiteRoot -Name "promogest_backup_ci.tar.gz"

    # A temporary wrapper records the actual scheduled principal, then calls the real checker.
    $identityLiteral = "'" + $identityPath.Replace("'", "''") + "'"
    $checkLiteral = "'" + $checkScript.Replace("'", "''") + "'"
    $wrapperContent = @'
param(
    [string]$BackupRoot,
    [string]$OffsiteDir,
    [int]$MaxAgeHours = 26,
    [int]$MinOffsiteCopies = 1
)
$ErrorActionPreference = "Stop"
[IO.File]::WriteAllText(__IDENTITY_PATH__, [System.Security.Principal.WindowsIdentity]::GetCurrent().Name)
try {
    & __CHECK_SCRIPT__ -BackupRoot $BackupRoot -OffsiteDir $OffsiteDir -MaxAgeHours $MaxAgeHours -MinOffsiteCopies $MinOffsiteCopies
    exit 0
}
catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
'@
    $wrapperContent = $wrapperContent.Replace("__IDENTITY_PATH__", $identityLiteral).Replace("__CHECK_SCRIPT__", $checkLiteral)
    [IO.File]::WriteAllText($wrapperPath, $wrapperContent, [Text.Encoding]::UTF8)

    $registrationAttempted = $true
    & $registerScript -BackupRoot $backupRoot -OffsiteDir $offsiteRoot -CheckScriptPath $wrapperPath

    $task = Get-ScheduledTask -TaskName $taskName -ErrorAction Stop
    $principalId = [string]$task.Principal.UserId
    $isSystemPrincipal = $principalId -match '^(SYSTEM|NT AUTHORITY\\SYSTEM|S-1-5-18)$'
    Assert-Check $isSystemPrincipal "registered task principal is SYSTEM (actual value: $principalId)"
    Assert-Check (
        [string]$task.Principal.LogonType -eq "ServiceAccount" -and
        [string]$task.Principal.RunLevel -eq "Highest"
    ) "task uses SYSTEM service-account logon at highest run level"

    $trigger = @($task.Triggers)[0]
    $triggerStart = [datetime]::Parse([string]$trigger.StartBoundary)
    Assert-Check (
        $trigger.DaysInterval -eq 1 -and
        $triggerStart.Hour -eq 6 -and
        $triggerStart.Minute -eq 0
    ) "task trigger is daily at 06:00 local time"

    $action = @($task.Actions)[0]
    $arguments = [string]$action.Arguments
    Assert-Check (
        [IO.Path]::GetFileName([string]$action.Execute) -ieq "powershell.exe" -and
        $arguments.Contains('-File "' + $wrapperPath + '"') -and
        $arguments.Contains('-BackupRoot "' + $backupRoot + '"') -and
        $arguments.Contains('-OffsiteDir "' + $offsiteRoot + '"') -and
        $arguments.Contains("-MaxAgeHours 26") -and
        $arguments.Contains("-MinOffsiteCopies 1")
    ) "scheduled action passes the isolated local/offsite roots and exact freshness policy"

    Assert-Check (
        $task.Settings.StartWhenAvailable -and
        [string]$task.Settings.MultipleInstances -eq "IgnoreNew"
    ) "missed runs are recovered and overlapping instances are suppressed"

    $success = Invoke-ScheduledMonitor
    Assert-Check ($success.LastTaskResult -eq 0) "real scheduled SYSTEM run succeeds with fresh local and offsite artefacts"

    $actualIdentity = (Get-Content -LiteralPath $identityPath -Raw).Trim()
    Assert-Check (
        [string]::Equals($actualIdentity, "NT AUTHORITY\SYSTEM", [StringComparison]::OrdinalIgnoreCase)
    ) "scheduled action actually executes under NT AUTHORITY\SYSTEM"

    # Keep the local artifact fresh, but make the offsite artifact stale to force a real failure.
    (Get-Item -LiteralPath $offsiteArtifact -Force).LastWriteTimeUtc = [DateTime]::UtcNow.AddDays(-3)
    $failure = Invoke-ScheduledMonitor
    Assert-Check ($failure.LastTaskResult -ne 0) "real SYSTEM task reports stale offsite data through non-zero LastTaskResult"

    Write-Host "All $($script:checks) live Windows Task Scheduler checks passed."
}
catch {
    Write-Host "::error title=Live Windows backup monitor::$($_.Exception.GetType().Name): $($_.Exception.Message)"
    throw
}
finally {
    try {
        if ($registrationAttempted) {
            $createdTask = Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
            if ($null -ne $createdTask) {
                $createdArguments = [string](@($createdTask.Actions)[0].Arguments)
                if (-not $createdArguments.Contains($wrapperPath)) {
                    throw "Refusing to delete $taskName because its action is not this test's temporary wrapper."
                }

                if ([string]$createdTask.State -eq "Running") {
                    Stop-ScheduledTask -TaskName $taskName -ErrorAction Stop
                    Wait-ForTaskReady -TimeoutSeconds 30
                }
                Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction Stop
                Write-Host "Removed temporary scheduled task $taskName."
            }
        }
    }
    finally {
        if (Test-Path -LiteralPath $workRoot) {
            Remove-Item -LiteralPath $workRoot -Recurse -Force -ErrorAction Stop
        }
    }
}

exit 0
