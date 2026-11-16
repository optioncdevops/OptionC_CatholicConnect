<#
.SYNOPSIS
    Deploys one verified component artifact into a new release folder and points its existing IIS application at it.

.DESCRIPTION
    Steps (each logged; any failure stops the script with exit 1 and leaves IIS as it was, unless the switch already
    happened, in which case the result says so and the caller - Deploy-Release.ps1 - rolls back):
       1. refuse if a required setting is unconfirmed; run Test-IISConfiguration.ps1 for the component (site,
          application, pool, bindings, server-owned files) - read-only
       2. verify the artifact SHA-256 against the value from the release manifest
       3. record the current state (physical path exactly as stored in IIS, pool, served version) to -StateFile
       4. extract into {deployment.directory}\Releases\{version}.partial-*, check the required files, then rename to
          {deployment.directory}\Releases\{version} (an existing complete folder of the same artifact is reused)
       5. copy the server-owned files (deployment.preserveFiles: web.config, appsettings*.json, ...) from the folder IIS
          serves today into the new folder, so production configuration is never replaced by the artifact's copy
       6. link the shared folders (deployment.sharedDirectories, e.g. serilogs) to {deployment.directory}\Shared\{name},
          so logs stay in one place across releases
       7. grant the pool identity read/execute on the release (modify on shared folders) and write release.json
       8. point the IIS application's root virtual directory at the new folder (nothing else in IIS changes)
       9. recycle only this component's pool when iis.recycleAppPool is true (backend; not needed for static files)
      10. health check (Test-ModuleHealth.ps1) including the served release.json version and startup errors

    Downtime: switching the physical path makes IIS restart that one application; requests during the restart
    (normally a few seconds for an API) can fail or wait. This is not a zero-downtime deployment.

.EXAMPLE
    ./Deploy-IISModule.ps1 -ComponentName api-parish -ArtifactPath .\api-parish.zip -ArtifactSha256 <sha> -Version 20261116.42 -CommitSha <sha> -StateFile .\state-api-parish.json
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $ComponentName,
    [Parameter(Mandatory = $true)][string] $ArtifactPath,
    [Parameter(Mandatory = $true)][ValidatePattern('^[0-9a-f]{64}$')][string] $ArtifactSha256,
    [Parameter(Mandatory = $true)][ValidatePattern('^\d{8}\.\d+$')][string] $Version,
    [Parameter(Mandatory = $true)][ValidatePattern('^[0-9a-f]{40}$')][string] $CommitSha,
    [Parameter(Mandatory = $true)][string] $StateFile,
    [string] $DeploymentId = ([guid]::NewGuid().ToString('N').Substring(0, 12)),
    [string] $Fingerprint,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $EnvironmentConfig = (Join-Path $PSScriptRoot '../config/environment.json'),
    [switch] $DryRun,
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

$startedUtc = (Get-Date).ToUniversalTime()
$result = [pscustomobject]@{
    component            = $ComponentName
    success              = $false
    dryRun               = [bool]$DryRun
    version              = $Version
    previousVersion      = $null
    previousPhysicalPath = $null
    newPhysicalPath      = $null
    switched             = $false
    recycled             = $false
    alreadyActive        = $false
    configDrift          = @()
    health               = $null
    error                = $null
    startedUtc           = $startedUtc.ToString('o')
    finishedUtc          = $null
}

function Write-Step { param([string] $Message, [string] $Level = 'INFO') Write-DeploymentLog $Message -Level $Level -Component $ComponentName }

try {
    $modules = Get-OptionCModules -Path $ModulesConfig
    $environment = Get-OptionCEnvironment -Path $EnvironmentConfig
    $component = Get-OptionCComponent -Modules $modules -Name $ComponentName

    # 1 - configuration and IIS target
    $unconfirmed = Get-OptionCUnconfirmedSettings -Component $component -Environment $environment
    if ($unconfirmed.Count) { throw "Not deployable until confirmed: $($unconfirmed -join '; ')" }
    $iisCheck = & (Join-Path $PSScriptRoot 'Test-IISConfiguration.ps1') -Components $ComponentName -ModulesConfig $ModulesConfig -EnvironmentConfig $EnvironmentConfig -PassThru
    $iisResult = @($iisCheck | Where-Object { $_.component -eq $ComponentName }) | Select-Object -First 1
    if (-not $iisResult -or -not $iisResult.success) { throw 'IIS configuration check failed (see the errors above). Nothing was changed.' }
    $app = $iisResult.current
    $pool = Get-OptionCAppPool -Name $component.iis.appPoolName -Environment $environment

    # 2 - artifact checksum
    if (-not (Test-Path -LiteralPath $ArtifactPath -PathType Leaf)) { throw "Artifact not found: $ArtifactPath" }
    $actualSha = Get-OptionCFileSha256 -Path $ArtifactPath
    if ($actualSha -ne $ArtifactSha256) { throw "Artifact checksum mismatch: expected $ArtifactSha256, got $actualSha. Nothing was changed." }
    Write-Step "Artifact checksum verified ($($ArtifactSha256.Substring(0, 16))...)."

    # 3 - current state
    $result.previousPhysicalPath = $app.physicalPath
    $servedRelease = Join-Path $app.physicalPathExpanded 'release.json'
    if (Test-Path -LiteralPath $servedRelease) { $result.previousVersion = (Read-OptionCJson -Path $servedRelease).version } else { $result.previousVersion = 'pre-pipeline' }
    $componentRoot = Get-OptionCComponentRoot -Component $component
    $releasesRoot = Join-Path $componentRoot 'Releases'
    $target = Join-Path $releasesRoot $Version
    $result.newPhysicalPath = $target
    $state = [pscustomobject]@{
        component            = $ComponentName
        deploymentId         = $DeploymentId
        capturedUtc          = $startedUtc.ToString('o')
        siteName             = $app.siteName
        applicationPath      = $app.applicationPath
        appPoolName          = $app.applicationPool
        previousPhysicalPath = $app.physicalPath
        previousVersion      = $result.previousVersion
        targetPhysicalPath   = $target
        targetVersion        = $Version
    }
    Write-Step "IIS serves $($result.previousVersion) from $($app.physicalPath); target $Version at $target."

    if ($DryRun) {
        Write-Step 'Dry run: checks passed; no folder created and IIS not changed.' 'SUCCESS'
        $result.success = $true
    }
    else {
        Write-OptionCJson -Object $state -Path $StateFile

        if ([string]::Equals([Environment]::ExpandEnvironmentVariables($app.physicalPath).TrimEnd('\', '/'), $target.TrimEnd('\', '/'), [StringComparison]::OrdinalIgnoreCase)) {
            $served = if (Test-Path -LiteralPath $servedRelease) { Read-OptionCJson -Path $servedRelease } else { $null }
            if ($served -and $served.artifactSha256 -eq $ArtifactSha256) {
                Write-Step "Release $Version is already active; nothing to switch." 'SUCCESS'
                $result.alreadyActive = $true
            }
            else { throw "IIS already serves $target, but it does not hold this artifact. Refusing to overwrite the live folder." }
        }

        if (-not $result.alreadyActive) {
            # 4 - release folder
            if (-not (Test-Path -LiteralPath $releasesRoot)) { New-Item -ItemType Directory -Path $releasesRoot -Force | Out-Null }
            $reuse = $false
            if (Test-Path -LiteralPath $target) {
                $marker = Join-Path $target 'release.json'
                if ((Test-Path -LiteralPath $marker) -and ((Read-OptionCJson -Path $marker).artifactSha256 -eq $ArtifactSha256) -and (Test-Path -LiteralPath (Join-Path $target '.release-complete'))) {
                    $reuse = $true
                    Write-Step "Release folder $target already holds this artifact; reusing it (server-owned files are refreshed)."
                }
                else {
                    $stale = "$target.replaced-$((Get-Date).ToUniversalTime().ToString('yyyyMMddHHmmss'))"
                    Move-Item -LiteralPath $target -Destination $stale
                    Write-Step "An incomplete or different folder for $Version existed; moved aside to $stale." 'WARN'
                }
            }
            if (-not $reuse) {
                $partial = "$target.partial-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
                Expand-OptionCZip -Path $ArtifactPath -Destination $partial
                $missing = Test-OptionCRequiredFiles -Root $partial -Required @($component.artifact.requiredFiles)
                if ($missing.Count) { throw "Extracted release is missing $($missing -join ', ')." }
                Move-Item -LiteralPath $partial -Destination $target
                Write-Step "Extracted to $target."
            }

            # 5 - server-owned configuration from the folder IIS serves today
            foreach ($pattern in @($component.deployment.preserveFiles)) {
                if (-not $pattern) { continue }
                $sources = @(Get-ChildItem -Path (Join-Path $app.physicalPathExpanded $pattern) -File -ErrorAction SilentlyContinue)
                foreach ($source in $sources) {
                    $destination = Join-Path $target $source.Name
                    if ((Test-Path -LiteralPath $destination) -and -not $reuse) {
                        if ((Get-OptionCFileSha256 -Path $destination) -ne (Get-OptionCFileSha256 -Path $source.FullName)) {
                            $result.configDrift += $source.Name
                            Write-Step "$($source.Name): the artifact copy differs from the server copy; the server copy is kept (configuration is managed on the server)." 'WARN'
                        }
                    }
                    Copy-Item -LiteralPath $source.FullName -Destination $destination -Force
                }
            }
            foreach ($file in @($component.deployment.requiredPreservedFiles)) {
                if ($file -and -not (Test-Path -LiteralPath (Join-Path $target $file))) { throw "Server-owned file $file is missing from the new release after the copy." }
            }

            # 6 - shared folders
            foreach ($folder in @($component.deployment.sharedDirectories)) {
                if (-not $folder) { continue }
                $link = Join-Path $target $folder
                $shared = Join-Path (Join-Path $componentRoot 'Shared') $folder
                if (Test-Path -LiteralPath $link) {
                    $item = Get-Item -LiteralPath $link -Force
                    if ($item.LinkType) { continue }
                    Remove-Item -LiteralPath $link -Recurse -Force   # a folder of that name shipped inside the artifact
                }
                New-OptionCJunction -Path $link -Target $shared
                $account = Resolve-OptionCPoolAccount -Pool $pool
                if ($account) { Grant-OptionCFolderAccess -Path $shared -Account $account -Rights 'M' }
            }

            # 7 - permissions and release marker
            $account = Resolve-OptionCPoolAccount -Pool $pool
            if ($account) { Grant-OptionCFolderAccess -Path $target -Account $account -Rights 'RX'; Write-Step "Granted read/execute to $account." }
            $releaseInfo = [pscustomobject]@{
                component      = $ComponentName
                version        = $Version
                commitSha      = $CommitSha
                artifactSha256 = $ArtifactSha256
                fingerprint    = $Fingerprint
                deploymentId   = $DeploymentId
                extractedUtc   = (Get-Date).ToUniversalTime().ToString('o')
            }
            Write-OptionCJson -Object $releaseInfo -Path (Join-Path $target 'release.json')
            Set-Content -LiteralPath (Join-Path $target '.release-complete') -Value $DeploymentId -Encoding ASCII

            # 8 - switch
            Set-OptionCIISPhysicalPath -SiteName $component.iis.siteName -ApplicationPath $component.iis.applicationPath -PhysicalPath $target -Environment $environment
            $result.switched = $true
            Write-Step "IIS application $($component.iis.siteName)$($component.iis.applicationPath) now points at $target."

            # 9 - recycle only this pool
            if ($component.iis.recycleAppPool) {
                $result.recycled = Invoke-OptionCAppPoolRecycle -PoolName $component.iis.appPoolName -Environment $environment
                if ($result.recycled) { Write-Step "Recycled application pool $($component.iis.appPoolName)." }
            }
        }

        # 10 - health
        Start-Sleep -Seconds ([int]$environment.healthCheck.warmupSeconds)
        $health = & (Join-Path $PSScriptRoot 'Test-ModuleHealth.ps1') -Components $ComponentName -ExpectedVersion $Version -SinceUtc $startedUtc -ModulesConfig $ModulesConfig -EnvironmentConfig $EnvironmentConfig -PassThru
        $result.health = @($health)
        if (@($health | Where-Object { -not $_.success }).Count) { throw 'Health check failed after the switch.' }
        $result.success = $true
        Write-Step "Deployed $Version." 'SUCCESS'
    }
}
catch {
    $result.error = $_.Exception.Message
    Write-Step $_.Exception.Message 'ERROR'
    if ($result.switched) { Write-Step 'IIS was switched to the new release; the caller must roll back (Rollback-IISModule.ps1 -StateFile).' 'ERROR' }
}
finally {
    $result.finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
}

if ($PassThru) { $result }
if (-not $result.success) { exit 1 }
exit 0
