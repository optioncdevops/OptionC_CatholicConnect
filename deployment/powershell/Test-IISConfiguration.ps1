<#
.SYNOPSIS
    Read-only check that the IIS target of each component is exactly what modules.json says, before anything changes.

.DESCRIPTION
    For every selected component (default: every component marked confirmed):
      - no required setting is still unconfirmed (null) in modules.json / environment.json
      - the IIS site exists and the application path exists in it
      - the application runs in the configured application pool, and the pool exists
      - the site bindings are exactly the expected bindings (protocol + binding information); nothing is added or missing
      - the pool is not shared with another application unless allowSharedAppPool is true (so a recycle cannot restart
        an unrelated site)
      - the current physical path exists; for backend components it holds web.config and appsettings.json (the
        server-owned files that every deployment carries forward), and the AspNetCoreModuleV2 handler is in web.config
      - the health URL port is one of the site's binding ports when the URL is on localhost
    Server prerequisites (-CheckPrerequisites): ASP.NET Core runtime of the configured major version, the IIS URL Rewrite
    module for frontends, free disk space on the deployment drive.

    Nothing is changed. Exit code 0 when every check passes, 1 otherwise.

.EXAMPLE
    ./Test-IISConfiguration.ps1 -Components api-parish,gateway -CheckPrerequisites
#>
[CmdletBinding()]
param(
    [string[]] $Components,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $EnvironmentConfig = (Join-Path $PSScriptRoot '../config/environment.json'),
    [switch] $CheckPrerequisites,
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

function Test-Prerequisites {
    param($Environment, [bool] $HasFrontend)
    $problems = @()
    if (-not (Test-OptionCIsWindows)) {
        Write-DeploymentLog 'Not running on Windows: server prerequisites are not checked (test mode).' -Level WARN
        return @()
    }
    $major = [int]$Environment.prerequisites.aspNetCoreRuntimeMajor
    $shared = Join-Path $env:ProgramFiles 'dotnet\shared\Microsoft.AspNetCore.App'
    $runtimes = @(Get-ChildItem -LiteralPath $shared -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like "$major.*" })
    if ($runtimes.Count -eq 0) { $problems += "ASP.NET Core $major runtime (Hosting Bundle) not found under $shared." }
    $modulesXml = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'module', '/xml') -Environment $Environment)
    $names = @()
    if ($modulesXml -and $modulesXml.appcmd.MODULE) { $names = @(@($modulesXml.appcmd.MODULE) | ForEach-Object { [string]$_.'MODULE.NAME' }) }
    if ($names -notcontains 'AspNetCoreModuleV2') { $problems += 'IIS module AspNetCoreModuleV2 is not installed (ASP.NET Core Hosting Bundle).' }
    if ($HasFrontend -and $Environment.prerequisites.requireUrlRewriteForFrontend -and $names -notcontains 'RewriteModule') {
        $problems += 'IIS URL Rewrite module (RewriteModule) is not installed; the frontend web.config needs it.'
    }
    $root = [Environment]::ExpandEnvironmentVariables([string]$Environment.deploymentRoot)
    if ($root) {
        $drive = [IO.Path]::GetPathRoot($root)
        $free = (New-Object System.IO.DriveInfo($drive)).AvailableFreeSpace / 1GB
        if ($free -lt [double]$Environment.prerequisites.minimumFreeDiskGB) { $problems += ("Only {0:N1} GB free on {1}." -f $free, $drive) }
    }
    return $problems
}

$results = @()
try {
    $modules = Get-OptionCModules -Path $ModulesConfig
    $environment = Get-OptionCEnvironment -Path $EnvironmentConfig
    $Components = @($Components | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $selected = if ($Components.Count) { @($Components | ForEach-Object { Get-OptionCComponent -Modules $modules -Name $_ }) }
                else { @($modules.components | Where-Object { $_.confirmed }) }
    if ($selected.Count -eq 0) { throw 'No component selected, and no component in modules.json is marked confirmed yet.' }

    foreach ($component in $selected) {
        $checks = New-Object System.Collections.Generic.List[string]
        $failures = New-Object System.Collections.Generic.List[string]
        $unconfirmed = Get-OptionCUnconfirmedSettings -Component $component -Environment $environment
        if ($unconfirmed.Count) {
            $failures.Add("Unconfirmed settings: $($unconfirmed -join '; ')")
            $results += [pscustomobject]@{ component = $component.name; success = $false; checks = @(); failures = $failures.ToArray(); current = $null }
            continue
        }

        $iis = $component.iis
        $app = Get-OptionCIISApplication -SiteName $iis.siteName -ApplicationPath $iis.applicationPath -Environment $environment
        if (-not $app) {
            $failures.Add("IIS site '$($iis.siteName)' with application '$($iis.applicationPath)' not found. The pipeline never creates sites.")
        }
        else {
            $checks.Add("Site '$($app.siteName)' application '$($app.applicationPath)' exists (site state $($app.siteState)).")

            if ($app.applicationPool -ne $iis.appPoolName) { $failures.Add("Application runs in pool '$($app.applicationPool)', modules.json says '$($iis.appPoolName)'.") }
            else { $checks.Add("Application pool '$($app.applicationPool)' matches.") }

            $pool = Get-OptionCAppPool -Name $iis.appPoolName -Environment $environment
            if (-not $pool) { $failures.Add("Application pool '$($iis.appPoolName)' not found.") }
            else {
                $checks.Add("Pool state $($pool.state), identity $($pool.identityType).")
                $others = @(Get-OptionCAppsInPool -PoolName $pool.name -Environment $environment | Where-Object { $_ -ne ($app.siteName + $app.applicationPath) -and $_ -ne ($app.siteName + $app.applicationPath.TrimEnd('/')) })
                if ($others.Count -and -not $iis.allowSharedAppPool) {
                    $failures.Add("Pool '$($pool.name)' also hosts $($others -join ', '); a recycle would restart them. Set allowSharedAppPool only if that is acceptable, or give the component its own pool (a separate, approved IIS change).")
                }
            }

            $expected = @($iis.expectedBindings | ForEach-Object { "{0} {1}" -f $_.protocol, $_.bindingInformation } | Sort-Object)
            $actual = @($app.bindings | ForEach-Object { "{0} {1}" -f $_.protocol, $_.bindingInformation } | Sort-Object)
            if (Compare-Object -ReferenceObject $expected -DifferenceObject $actual) {
                $failures.Add("Bindings differ. Expected [$($expected -join '; ')], IIS has [$($actual -join '; ')]. The pipeline never changes bindings.")
            }
            else { $checks.Add("Bindings match: $($actual -join '; ').") }

            $physical = $app.physicalPathExpanded
            if (-not (Test-Path -LiteralPath $physical -PathType Container)) { $failures.Add("Current physical path does not exist: $physical") }
            else {
                $checks.Add("Current physical path: $physical")
                foreach ($file in @($component.deployment.requiredPreservedFiles)) {
                    if (-not $file) { continue }
                    if (-not (Test-Path -LiteralPath (Join-Path $physical $file) -PathType Leaf)) {
                        $failures.Add("Server-owned file '$file' not found in $physical; it must exist before a deployment can carry it forward.")
                    }
                }
                if ($component.type -ne 'frontend') {
                    $webConfig = Join-Path $physical 'web.config'
                    if ((Test-Path -LiteralPath $webConfig) -and ((Get-Content -LiteralPath $webConfig -Raw) -notmatch 'AspNetCoreModuleV2')) {
                        $failures.Add('web.config does not use the AspNetCoreModuleV2 handler.')
                    }
                }
            }

            $healthUri = $null
            try { $healthUri = [Uri][string]$component.health.url } catch { $failures.Add("health.url is not a valid URL: $($component.health.url)") }
            if ($healthUri -and $healthUri.Host -in @('localhost', '127.0.0.1')) {
                $ports = @($app.bindings | ForEach-Object { ($_.bindingInformation -split ':')[1] })
                if ($ports -notcontains [string]$healthUri.Port) { $failures.Add("health.url port $($healthUri.Port) is not a binding port of the site ($($ports -join ', ')).") }
                else { $checks.Add("Health URL port $($healthUri.Port) is bound by the site.") }
            }
        }

        $results += [pscustomobject]@{
            component = $component.name
            success   = ($failures.Count -eq 0)
            checks    = $checks.ToArray()
            failures  = $failures.ToArray()
            current   = $app
        }
    }

    if ($CheckPrerequisites) {
        $problems = @(Test-Prerequisites -Environment $environment -HasFrontend (@($selected | Where-Object { $_.type -eq 'frontend' }).Count -gt 0))
        $results += [pscustomobject]@{ component = '(server prerequisites)'; success = (@($problems).Count -eq 0); checks = @(); failures = @($problems); current = $null }
    }
}
catch {
    $results += [pscustomobject]@{ component = '(configuration)'; success = $false; checks = @(); failures = @($_.Exception.Message); current = $null }
}

foreach ($r in $results) {
    foreach ($c in $r.checks) { Write-DeploymentLog $c -Component $r.component }
    foreach ($f in $r.failures) { Write-DeploymentLog $f -Level ERROR -Component $r.component }
    if ($r.success) { Write-DeploymentLog 'IIS configuration OK' -Level SUCCESS -Component $r.component }
}
$ok = @($results | Where-Object { -not $_.success }).Count -eq 0
if ($PassThru) { $results }
if (-not $ok) { exit 1 }
exit 0
