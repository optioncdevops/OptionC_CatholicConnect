<#
.SYNOPSIS
    Points one component's IIS application back at an earlier folder and checks that it is healthy again.

.DESCRIPTION
    Three ways to choose the target:
      -StateFile   the pre-deployment state written by Deploy-IISModule.ps1 (automatic rollback during a deployment)
      -ToPrevious  the folder that was active before the current one, from {deploymentRoot}\_state\deployed.json
      -ToVersion   a release folder still kept under {deployment.directory}\Releases\{version}
    The previous folder is never deleted by a deployment (pruning keeps the current and the previous one), so the
    rollback only changes the physical path back. Only this component's pool is recycled (when iis.recycleAppPool is
    true). Configuration files are not touched: the old folder still has the server-owned files it had.

.EXAMPLE
    ./Rollback-IISModule.ps1 -ComponentName api-parish -ToPrevious
    ./Rollback-IISModule.ps1 -ComponentName api-parish -ToVersion 20261115.40
#>
[CmdletBinding(DefaultParameterSetName = 'Previous')]
param(
    [Parameter(Mandatory = $true)][string] $ComponentName,
    [Parameter(Mandatory = $true, ParameterSetName = 'State')][string] $StateFile,
    [Parameter(Mandatory = $true, ParameterSetName = 'Previous')][switch] $ToPrevious,
    [Parameter(Mandatory = $true, ParameterSetName = 'Version')][ValidatePattern('^\d{8}\.\d+$')][string] $ToVersion,
    [string] $DeploymentId = ('rollback-' + [guid]::NewGuid().ToString('N').Substring(0, 8)),
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $EnvironmentConfig = (Join-Path $PSScriptRoot '../config/environment.json'),
    [switch] $NoStateUpdate,
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

$startedUtc = (Get-Date).ToUniversalTime()
$result = [pscustomobject]@{
    component        = $ComponentName
    success          = $false
    fromPhysicalPath = $null
    toPhysicalPath   = $null
    toVersion        = $null
    recycled         = $false
    health           = $null
    error            = $null
}

try {
    $modules = Get-OptionCModules -Path $ModulesConfig
    $environment = Get-OptionCEnvironment -Path $EnvironmentConfig
    $component = Get-OptionCComponent -Modules $modules -Name $ComponentName
    $iis = $component.iis
    if (-not $iis.siteName -or -not $iis.appPoolName) { throw 'IIS site and pool are not configured for this component.' }

    switch ($PSCmdlet.ParameterSetName) {
        'State' {
            $state = Read-OptionCJson -Path $StateFile
            if ($state.component -ne $ComponentName) { throw "State file is for $($state.component), not $ComponentName." }
            $target = [string]$state.previousPhysicalPath
            $result.toVersion = [string]$state.previousVersion
        }
        'Previous' {
            $deployed = Get-OptionCDeployedState -Environment $environment
            if (-not $deployed.components.PSObject.Properties[$ComponentName]) { throw "No deployment of $ComponentName is recorded in deployed.json; use -ToVersion or -StateFile." }
            $entry = $deployed.components.$ComponentName
            $target = [string]$entry.previousPhysicalPath
            $result.toVersion = [string]$entry.previousVersion
        }
        'Version' {
            $target = Join-Path (Join-Path (Get-OptionCComponentRoot -Component $component) 'Releases') $ToVersion
            if (-not (Test-Path -LiteralPath (Join-Path $target '.release-complete'))) { throw "Release folder $target is missing or incomplete." }
            $result.toVersion = $ToVersion
        }
    }
    if (-not $target) { throw 'No rollback target is known.' }
    if (-not (Test-Path -LiteralPath ([Environment]::ExpandEnvironmentVariables($target)) -PathType Container)) { throw "Rollback target folder does not exist: $target" }
    $result.toPhysicalPath = $target

    $app = Get-OptionCIISApplication -SiteName $iis.siteName -ApplicationPath $iis.applicationPath -Environment $environment
    if (-not $app) { throw "IIS application $($iis.siteName)$($iis.applicationPath) not found." }
    if ($app.applicationPool -ne $iis.appPoolName) { throw "IIS application pool is '$($app.applicationPool)', expected '$($iis.appPoolName)'. Not changed." }
    $result.fromPhysicalPath = $app.physicalPath

    if ($app.physicalPath -eq $target) {
        Write-DeploymentLog "IIS already serves $target; no switch needed." -Component $ComponentName
    }
    else {
        Set-OptionCIISPhysicalPath -SiteName $iis.siteName -ApplicationPath $iis.applicationPath -PhysicalPath $target -Environment $environment
        Write-DeploymentLog "Rolled back: $($app.physicalPath) -> $target" -Level WARN -Component $ComponentName
        if ($iis.recycleAppPool) {
            $result.recycled = Invoke-OptionCAppPoolRecycle -PoolName $iis.appPoolName -Environment $environment
        }
    }

    Start-Sleep -Seconds ([int]$environment.healthCheck.warmupSeconds)
    $releaseFile = Join-Path ([Environment]::ExpandEnvironmentVariables($target)) 'release.json'
    $expected = if (Test-Path -LiteralPath $releaseFile) { (Read-OptionCJson -Path $releaseFile).version } else { $null }
    $healthArgs = @{ Components = $ComponentName; ModulesConfig = $ModulesConfig; EnvironmentConfig = $EnvironmentConfig; PassThru = $true }
    if ($expected) { $healthArgs.ExpectedVersion = $expected }
    $health = & (Join-Path $PSScriptRoot 'Test-ModuleHealth.ps1') @healthArgs
    $result.health = @($health)
    if (@($health | Where-Object { -not $_.success }).Count) { throw 'The component is not healthy after the rollback. Investigate immediately (see Doc/Deployment/ROLLBACK.md).' }

    if (-not $NoStateUpdate) {
        $released = if (Test-Path -LiteralPath $releaseFile) { Read-OptionCJson -Path $releaseFile } else { $null }
        Set-OptionCDeployedComponent -Environment $environment -Name $ComponentName -Entry ([pscustomobject]@{
                version              = if ($released) { $released.version } else { 'pre-pipeline' }
                commitSha            = if ($released) { $released.commitSha } else { $null }
                fingerprint          = if ($released -and $released.PSObject.Properties['fingerprint']) { $released.fingerprint } else { $null }
                physicalPath         = $target
                previousPhysicalPath = $app.physicalPath
                previousVersion      = $null
                deploymentId         = $DeploymentId
                deployedUtc          = (Get-Date).ToUniversalTime().ToString('o')
                action               = 'rollback'
            })
    }
    $result.success = $true
    Write-DeploymentLog "Rollback complete; serving $($result.toVersion)." -Level SUCCESS -Component $ComponentName
}
catch {
    $result.error = $_.Exception.Message
    Write-DeploymentLog "Rollback failed: $($_.Exception.Message)" -Level ERROR -Component $ComponentName
}

if ($PassThru) { $result }
if (-not $result.success) { exit 1 }
exit 0
