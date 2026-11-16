<#
.SYNOPSIS
    Production deployment of a verified release: selected components, in order, as one group, with rollback and audit.

.DESCRIPTION
    Runs on the self-hosted production runner after the GitHub "production" environment approval, or by hand on the
    server. It never builds and never touches the database.

      1. start the audit log {logRoot}\{yyyy-MM-dd}\deployment-NNN.log and take the deployment lock
      2. Validate-Release.ps1: manifest, SHA256SUMS, artifact checksums, zip safety, required files, expected commit
      3. resolve the components:
           auto  = components whose source fingerprint differs from what deployed.json records as running
                   (a component never deployed by the pipeline is NOT included: select it by name the first time)
           all   = every component of the release that is confirmed in modules.json
           names = a comma-separated list
      4. Test-IISConfiguration.ps1 for all of them before anything changes (any failure = nothing is deployed)
      5. record the current state of every component (physical path, version) in {stateRoot}\deployments\{id}\
      6. deploy in dependency order: backend APIs, then the gateway, then frontends (Deploy-IISModule.ps1)
      7. after all switches: gateway routing check (Test-GatewayHealth.ps1) for the deployed APIs and the gateway
      8. on any failure: roll back every component already switched in this run, newest first (RollbackScope Group,
         the default, because the components of one release are built together), or only the failed one
         (RollbackScope Component); then health-check them again
      9. on success: update deployed.json, prune old release folders (keeping the newest releasesToKeep plus the
         current and the previous one), write the JSON record

    Exit codes: 0 deployed; 1 failed and rolled back; 2 failed and the rollback also failed (manual action needed);
    3 refused before any change (validation, configuration or IIS check).

.EXAMPLE
    ./Deploy-Release.ps1 -ReleaseDirectory D:\OptionC\Incoming\20261116.42 -Components api-parish,frontend-parish -ExpectedCommitSha <sha>
    ./Deploy-Release.ps1 -ReleaseDirectory .\bundle -Components auto -DryRun
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $ReleaseDirectory,
    [string] $Components = 'auto',
    [string] $ExpectedCommitSha,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $EnvironmentConfig = (Join-Path $PSScriptRoot '../config/environment.json'),
    [ValidateSet('Group', 'Component')][string] $RollbackScope = 'Group',
    [string] $DeploymentId,
    [string] $GitHubRunId = $env:GITHUB_RUN_ID,
    [string] $GitHubRunUrl,
    [string] $RequestedBy = $env:GITHUB_ACTOR,
    [string] $ApprovedBy,
    [switch] $DryRun,
    [switch] $SkipPrune
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

$exitCode = 3
$startedUtc = (Get-Date).ToUniversalTime()
if (-not $DeploymentId) { $DeploymentId = $startedUtc.ToString('yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0, 6) }
$record = [ordered]@{
    deploymentId        = $DeploymentId
    status              = 'Started'
    rollbackStatus      = 'NotRequired'
    dryRun              = [bool]$DryRun
    applicationVersion  = $null
    commitSha           = $null
    githubRunId         = $GitHubRunId
    githubRunUrl        = $GitHubRunUrl
    requestedBy         = $RequestedBy
    approvedBy          = $ApprovedBy
    serviceIdentity     = [Environment]::UserDomainName + '\' + [Environment]::UserName
    machine             = [Environment]::MachineName
    startedUtc          = $startedUtc.ToString('o')
    finishedUtc         = $null
    componentsRequested = $Components
    components          = @()
    iisSitesAffected    = @()
    gatewayCheck        = $null
    failureReason       = $null
    databaseChanges     = 'None applied (policy: application deployment never changes the database)'
}
$lockFile = $null
$deployed = @()      # component results that were switched, in order

function Invoke-GroupRollback {
    <# Rolls back the switched components of this run, newest first; returns $true when all succeeded. #>
    param([array] $Switched)
    $toRollBack = @(if ($RollbackScope -eq 'Group') { $Switched } else { $Switched | Where-Object { -not $_.success } })
    if ($toRollBack.Count -gt 1) { [array]::Reverse($toRollBack) }
    $ok = $true
    $count = 0
    foreach ($d in $toRollBack) {
        if ($d.alreadyActive) { continue }
        $count++
        $c = $record.components | Where-Object { $_.name -eq $d.component } | Select-Object -First 1
        Write-DeploymentLog "Rolling back $($d.component) to $($d.previousPhysicalPath) ($($d.previousVersion))." -Level WARN
        $rb = & (Join-Path $PSScriptRoot 'Rollback-IISModule.ps1') -ComponentName $d.component -StateFile $c.stateFile -DeploymentId $DeploymentId -NoStateUpdate `
            -ModulesConfig $ModulesConfig -EnvironmentConfig $EnvironmentConfig -PassThru
        $rb = @($rb | Where-Object { $_ -and $_.PSObject.Properties['toPhysicalPath'] }) | Select-Object -Last 1
        $c.rollback = [pscustomobject]@{ success = [bool]$rb.success; toPhysicalPath = $rb.toPhysicalPath; error = $rb.error }
        if (-not $rb.success) { $ok = $false }
    }
    if ($count -eq 0) { $record.rollbackStatus = 'NotRequired (nothing was switched)' }
    elseif ($ok) { $record.rollbackStatus = 'RolledBack' }
    else { $record.rollbackStatus = 'RollbackFailed'; Write-DeploymentLog 'ROLLBACK FAILED: production needs manual action now (Doc/Deployment/ROLLBACK.md).' -Level ERROR }
    return $ok
}

try {
    $modules = Get-OptionCModules -Path $ModulesConfig
    $environment = Get-OptionCEnvironment -Path $EnvironmentConfig
    foreach ($field in @('deploymentRoot', 'logRoot')) {
        if ([string]::IsNullOrWhiteSpace([string]$environment.$field)) { throw "environment.json $field is not set; confirm it from the server inventory first." }
    }
    $manifest = Read-OptionCJson -Path (Join-Path $ReleaseDirectory 'release-manifest.json')
    $record.applicationVersion = $manifest.version
    $record.commitSha = $manifest.commitSha

    # 1 - log and lock
    $null = Start-DeploymentLog -LogRoot ([Environment]::ExpandEnvironmentVariables([string]$environment.logRoot)) -DeploymentId $DeploymentId -Header @{
        'Application version' = $manifest.version; 'Commit' = $manifest.commitSha; 'GitHub run' = $GitHubRunId; 'Run URL' = $GitHubRunUrl
        'Requested by' = $RequestedBy; 'Approved by' = $ApprovedBy; 'Service identity' = $record.serviceIdentity; 'Machine' = $record.machine
        'Components requested' = $Components; 'Rollback scope' = $RollbackScope; 'Dry run' = [bool]$DryRun
    }
    $stateRoot = Get-OptionCStateRoot -Environment $environment
    if (-not (Test-Path -LiteralPath $stateRoot)) { New-Item -ItemType Directory -Path $stateRoot -Force | Out-Null }
    $lockFile = Join-Path $stateRoot 'deploy.lock'
    try {
        $stream = [IO.File]::Open($lockFile, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        $bytes = [Text.Encoding]::UTF8.GetBytes("$DeploymentId $GitHubRunId $($startedUtc.ToString('o'))")
        $stream.Write($bytes, 0, $bytes.Length); $stream.Dispose()
    }
    catch {
        $holder = if (Test-Path -LiteralPath $lockFile) { Get-Content -LiteralPath $lockFile -Raw } else { 'unknown' }
        $lockFile = $null
        throw "Another deployment holds the lock ($holder). If no deployment is running, remove $stateRoot\deploy.lock after checking."
    }

    # 2 - release validation
    $validation = & (Join-Path $PSScriptRoot 'Validate-Release.ps1') -ReleaseDirectory $ReleaseDirectory -ExpectedCommitSha $ExpectedCommitSha -ModulesConfig $ModulesConfig -PassThru
    if (-not $validation.success) { throw "Release validation failed: $($validation.errors -join ' | ')" }

    # 3 - component selection
    $inRelease = @($manifest.components | ForEach-Object { $_.name })
    $state = Get-OptionCDeployedState -Environment $environment
    $selection = @()
    switch -Regex ($Components.Trim()) {
        '^auto$' {
            foreach ($entry in $manifest.components) {
                $def = Get-OptionCComponent -Modules $modules -Name $entry.name
                if (-not $def.confirmed) { continue }
                if (-not $state.components.PSObject.Properties[$entry.name]) {
                    Write-DeploymentLog "$($entry.name): never deployed by the pipeline; not included by 'auto' (select it by name for its first deployment)." -Level WARN
                    continue
                }
                if ($state.components.($entry.name).fingerprint -ne $entry.fingerprint) { $selection += $entry.name }
            }
        }
        '^all$' { $selection = @($manifest.components | Where-Object { (Get-OptionCComponent -Modules $modules -Name $_.name).confirmed } | ForEach-Object { $_.name }) }
        default {
            $selection = @($Components -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
            foreach ($name in $selection) {
                if ($name -notin $inRelease) { throw "Component '$name' is not in release $($manifest.version)." }
            }
        }
    }
    if ($selection.Count -eq 0) {
        Write-DeploymentLog 'Nothing to deploy: every selected component already runs this source.' -Level SUCCESS
        $record.status = 'NothingToDeploy'
        $exitCode = 0
    }
    else {
        $orderIndex = @{}
        $i = 0; foreach ($t in $modules.deploymentOrder) { $orderIndex[$t] = $i++ }
        $ordered = @($selection | ForEach-Object { Get-OptionCComponent -Modules $modules -Name $_ } |
            Sort-Object @{ Expression = { $orderIndex[$_.type] } }, @{ Expression = { $_.name } })
        Write-DeploymentLog ("Deployment group (in order): {0}" -f (($ordered | ForEach-Object { $_.name }) -join ', '))

        # 4 - IIS checks before any change
        $iis = & (Join-Path $PSScriptRoot 'Test-IISConfiguration.ps1') -Components ($ordered | ForEach-Object { $_.name }) -CheckPrerequisites -ModulesConfig $ModulesConfig -EnvironmentConfig $EnvironmentConfig -PassThru
        if (@($iis | Where-Object { -not $_.success }).Count) { throw 'IIS configuration checks failed; nothing was changed.' }
        $record.iisSitesAffected = @($ordered | ForEach-Object { "$($_.iis.siteName)$($_.iis.applicationPath) (pool $($_.iis.appPoolName))" })

        # 5/6 - deploy
        $runState = Join-Path (Join-Path $stateRoot 'deployments') $DeploymentId
        New-Item -ItemType Directory -Path $runState -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $ReleaseDirectory 'release-manifest.json') -Destination (Join-Path $runState 'release-manifest.json')
        $exitCode = 1
        $failure = $null
        foreach ($component in $ordered) {
            $entry = $manifest.components | Where-Object { $_.name -eq $component.name } | Select-Object -First 1
            $stateFile = Join-Path $runState "$($component.name).pre-deploy.json"
            $r = & (Join-Path $PSScriptRoot 'Deploy-IISModule.ps1') -ComponentName $component.name -ArtifactPath (Join-Path $ReleaseDirectory $entry.artifact) `
                -ArtifactSha256 $entry.sha256 -Version $manifest.version -CommitSha $manifest.commitSha -StateFile $stateFile -DeploymentId $DeploymentId -Fingerprint ([string]$entry.fingerprint) `
                -ModulesConfig $ModulesConfig -EnvironmentConfig $EnvironmentConfig -DryRun:$DryRun -PassThru
            $r = @($r | Where-Object { $_ -and $_.PSObject.Properties['component'] -and $_.component -eq $component.name -and $_.PSObject.Properties['switched'] }) | Select-Object -Last 1
            $record.components += [pscustomobject]@{
                name = $component.name; previousVersion = $r.previousVersion; newVersion = $manifest.version
                previousPhysicalPath = $r.previousPhysicalPath; newPhysicalPath = $r.newPhysicalPath
                switched = $r.switched; recycled = $r.recycled; success = $r.success; configDrift = $r.configDrift
                health = @($r.health | ForEach-Object { [pscustomobject]@{ success = $_.success; failures = $_.failures } }); error = $r.error
                rollback = $null; fingerprint = $entry.fingerprint; stateFile = $stateFile
            }
            if ($r.switched -or $r.alreadyActive) { $deployed += $r }
            if (-not $r.success) { $failure = "$($component.name): $($r.error)"; break }
        }

        # 7 - gateway routing for the deployed APIs
        if (-not $failure -and -not $DryRun) {
            $apis = @($ordered | Where-Object { $_.type -eq 'backend-api' } | ForEach-Object { $_.name })
            if ($apis.Count -or @($ordered | Where-Object { $_.type -eq 'gateway' }).Count) {
                $gw = & (Join-Path $PSScriptRoot 'Test-GatewayHealth.ps1') -Services $apis -ModulesConfig $ModulesConfig -EnvironmentConfig $EnvironmentConfig -PassThru
                $record.gatewayCheck = $gw
                if (-not $gw.success) { $failure = 'Gateway routing check failed after the deployment.' }
            }
        }

        if (-not $failure) {
            if (-not $DryRun) {
                foreach ($c in $record.components) {
                    Set-OptionCDeployedComponent -Environment $environment -Name $c.name -Entry ([pscustomobject]@{
                            version = $manifest.version; commitSha = $manifest.commitSha; fingerprint = $c.fingerprint
                            physicalPath = $c.newPhysicalPath; previousPhysicalPath = $c.previousPhysicalPath; previousVersion = $c.previousVersion
                            deploymentId = $DeploymentId; deployedUtc = (Get-Date).ToUniversalTime().ToString('o'); githubRunId = $GitHubRunId; action = 'deploy'
                        })
                }
                if (-not $SkipPrune) {
                    foreach ($c in $ordered) {
                        $releases = Join-Path (Get-OptionCComponentRoot -Component $c) 'Releases'
                        $keep = @(($record.components | Where-Object { $_.name -eq $c.name }) | ForEach-Object { $_.newPhysicalPath; $_.previousPhysicalPath } | Where-Object { $_ } | ForEach-Object { [Environment]::ExpandEnvironmentVariables($_).TrimEnd('\', '/') })
                        $complete = @(Get-ChildItem -LiteralPath $releases -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^\d{8}\.\d+$' -and (Test-Path -LiteralPath (Join-Path $_.FullName '.release-complete')) } | Sort-Object { [datetime](Get-Item -LiteralPath $_.FullName).CreationTimeUtc } -Descending)
                        $retain = @($complete | Select-Object -First ([int]$environment.releasesToKeep) | ForEach-Object { $_.FullName.TrimEnd('\', '/') }) + $keep
                        foreach ($old in $complete) {
                            if ($retain -contains $old.FullName.TrimEnd('\', '/')) { continue }
                            foreach ($link in @(Get-ChildItem -LiteralPath $old.FullName -Force | Where-Object { $_.LinkType })) { $link.Delete() }   # never follow shared-folder links
                            Remove-Item -LiteralPath $old.FullName -Recurse -Force
                            Write-DeploymentLog "Pruned old release $($old.FullName)." -Component $c.name
                        }
                    }
                }
            }
            $record.status = if ($DryRun) { 'DryRunSucceeded' } else { 'Succeeded' }
            $exitCode = 0
            if ($DryRun) { Write-DeploymentLog ("Dry run {0} of v{1}: every check passed; nothing was changed." -f $DeploymentId, $manifest.version) -Level SUCCESS }
            else { Write-DeploymentLog ("Deployment {0} of v{1} succeeded." -f $DeploymentId, $manifest.version) -Level SUCCESS }
        }
        else {
            # 8 - rollback
            $record.failureReason = $failure
            Write-DeploymentLog "Deployment failed: $failure" -Level ERROR
            $rollbackOk = Invoke-GroupRollback -Switched $deployed
            $record.status = 'Failed'
            $exitCode = if ($rollbackOk) { 1 } else { 2 }
        }
    }
}
catch {
    $record.failureReason = $_.Exception.Message
    $record.status = if ($exitCode -eq 3) { 'Refused' } else { 'Failed' }
    Write-DeploymentLog "Deployment stopped: $($_.Exception.Message)" -Level ERROR
    if ($deployed.Count -gt 0) {
        Write-DeploymentLog 'Components were switched before the stop; rolling them back.' -Level ERROR
        $exitCode = if (Invoke-GroupRollback -Switched $deployed) { 1 } else { 2 }
    }
}
finally {
    $record.finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
    $recordFile = Complete-DeploymentLog -Record ([pscustomobject]$record)
    if ($lockFile -and (Test-Path -LiteralPath $lockFile)) { Remove-Item -LiteralPath $lockFile -Force }
    if ($env:GITHUB_STEP_SUMMARY) {
        $lines = @("### Production deployment $DeploymentId", '', "Status: **$($record.status)** - rollback: $($record.rollbackStatus)", '',
            "Release v$($record.applicationVersion), commit ``$($record.commitSha)``", '', '| Component | Previous | New | Result | Rollback |', '|---|---|---|---|---|')
        foreach ($c in $record.components) { $lines += "| $($c.name) | $($c.previousVersion) | $($c.newVersion) | $(if ($c.success) { 'ok' } else { 'failed' }) | $(if ($c.rollback) { if ($c.rollback.success) { 'rolled back' } else { 'FAILED' } } else { '-' }) |" }
        if ($record.failureReason) { $lines += ''; $lines += "Failure: $($record.failureReason)" }
        Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $lines -Encoding UTF8
    }
    if ($env:GITHUB_OUTPUT -and $recordFile) {
        Add-Content -LiteralPath $env:GITHUB_OUTPUT -Value @("record_file=$recordFile", "log_file=$($global:OptionCDeploymentLogContext.LogFile)", "status=$($record.status)") -Encoding UTF8
    }
}
exit $exitCode
