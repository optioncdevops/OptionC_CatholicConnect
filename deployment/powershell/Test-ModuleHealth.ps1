<#
.SYNOPSIS
    Health check of one or more deployed components, using only endpoints the application already has.

.DESCRIPTION
    The application has no dedicated /health endpoint, so the checks use what every host serves today:
      backend API  GET {health.url} - by default http://localhost:{port}/swagger/docs.json, served anonymously by
                   UseCommonAppSetup (CatholicConnect.Core) - must answer 200 with valid JSON. This proves the process
                   started, configuration loaded and the pipeline answers on its existing port.
      gateway      GET {health.url} - the start page at / (Program.cs MapGet("/")) - must answer 200.
      frontend     GET {health.url} must answer 200 and contain <div id="root">; every /assets/*.js and *.css that
                   index.html references must answer 200 (the entry point and its bundle load).
    With -ExpectedVersion the release.json in the folder IIS currently serves must carry that version (the manifest is
    checked against what is really deployed). With -SinceUtc the Windows event log (ASP.NET Core Module) and the
    component's Serilog files are scanned for startup failures written after that time.

.EXAMPLE
    ./Test-ModuleHealth.ps1 -Components api-parish,frontend-parish
    ./Test-ModuleHealth.ps1 -Components api-parish -ExpectedVersion 20261116.42 -SinceUtc (Get-Date).ToUniversalTime().AddMinutes(-5)
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string[]] $Components,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $EnvironmentConfig = (Join-Path $PSScriptRoot '../config/environment.json'),
    [string] $ExpectedVersion,
    [Nullable[datetime]] $SinceUtc,
    [int] $Retries = -1,
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

function Get-StartupErrors {
    param($Component, $App, $Environment, [datetime] $Since)
    $found = @()
    # Serilog daily files in the served folder (serilogs/ is shared between releases through a junction)
    if ($App -and $Component.logs -and $Component.logs.PSObject.Properties['serilogPattern'] -and $Environment.logValidation.failOnSerilogFatal) {
        $pattern = Join-Path $App.physicalPathExpanded $Component.logs.serilogPattern
        foreach ($file in @(Get-ChildItem -Path $pattern -File -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTimeUtc -ge $Since })) {
            $hits = @(Select-String -LiteralPath $file.FullName -Pattern '\[FTL\]' -SimpleMatch:$false -ErrorAction SilentlyContinue | Select-Object -Last 3)
            foreach ($h in $hits) {
                if ($h.Line -match '^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})') {
                    $stamp = [datetime]::Parse($Matches[1]).ToUniversalTime()
                    if ($stamp -lt $Since.AddMinutes(-1)) { continue }
                }
                $found += "Serilog fatal in $($file.Name): $(Protect-LogText ($h.Line.Substring(0, [Math]::Min(300, $h.Line.Length))))"
            }
        }
    }
    # ASP.NET Core Module errors in the Application event log for this pool
    if ((Test-OptionCIsWindows) -and $Environment.logValidation.failOnEventLogErrors -and $Component.type -ne 'frontend') {
        try {
            $events = @(Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = @($Environment.logValidation.eventLogProviders); Level = 2; StartTime = $Since.ToLocalTime() } -ErrorAction Stop)
            foreach ($e in $events) {
                if ($e.Message -match [regex]::Escape($Component.iis.appPoolName) -or $e.Message -match [regex]::Escape([string]$App.physicalPathExpanded)) {
                    $found += "Event log ($($e.ProviderName), $($e.TimeCreated.ToString('s'))): $(Protect-LogText (($e.Message -split "`r?`n")[0]))"
                }
            }
        }
        catch [System.Exception] {
            if ($_.Exception.Message -notmatch 'No events were found') { Write-DeploymentLog "Event log could not be read: $($_.Exception.Message)" -Level WARN -Component $Component.name }
        }
    }
    return $found
}

$results = @()
try {
    $modules = Get-OptionCModules -Path $ModulesConfig
    $environment = Get-OptionCEnvironment -Path $EnvironmentConfig
    $hc = $environment.healthCheck
    $tries = if ($Retries -ge 0) { $Retries } else { [int]$hc.retries }
    $Components = @($Components | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })

    foreach ($name in $Components) {
        $component = Get-OptionCComponent -Modules $modules -Name $name
        $checks = @()
        $failures = @()
        $url = [string]$component.health.url
        if (-not $url) { $failures += 'health.url is not configured.' }
        else {
            $expectStatus = if ($component.health.expectStatus) { [int]$component.health.expectStatus } else { 200 }
            $expectContent = if ($component.health.PSObject.Properties['expectContent']) { [string]$component.health.expectContent } else { $null }
            $expectJson = $component.health.PSObject.Properties['expectJson'] -and [bool]$component.health.expectJson
            $r = Test-OptionCHttpEndpoint -Url $url -ExpectStatus $expectStatus -ExpectContent $expectContent -ExpectJson:$expectJson -Retries $tries -DelaySeconds ([int]$hc.delaySeconds) -TimeoutSeconds ([int]$hc.timeoutSeconds)
            $checks += [pscustomobject]@{ check = 'endpoint'; url = $url; success = $r.success; detail = $r.detail; attempts = $r.attempts; elapsedMs = $r.elapsedMs }
            if (-not $r.success) { $failures += "GET $url -> $($r.detail) after $($r.attempts) attempt(s)." }

            if ($r.success -and $component.type -eq 'frontend' -and $component.health.checkAssets) {
                $refs = @([regex]::Matches([string]$r.body, '(?:src|href)="(/assets/[^"]+\.(?:js|css))"') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
                if ($refs.Count -eq 0) { $failures += 'index.html references no /assets script or stylesheet.' }
                $origin = ([Uri]$url).GetLeftPart([UriPartial]::Authority)
                foreach ($ref in $refs) {
                    $a = Test-OptionCHttpEndpoint -Url ($origin + $ref) -Retries 2 -DelaySeconds 2 -TimeoutSeconds ([int]$hc.timeoutSeconds)
                    $checks += [pscustomobject]@{ check = 'asset'; url = $a.url; success = $a.success; detail = $a.detail; attempts = $a.attempts; elapsedMs = $a.elapsedMs }
                    if (-not $a.success) { $failures += "Asset $ref -> $($a.detail)." }
                }
            }
        }

        $app = $null
        if ($component.iis.siteName -and ($ExpectedVersion -or $SinceUtc)) {
            try { $app = Get-OptionCIISApplication -SiteName $component.iis.siteName -ApplicationPath $component.iis.applicationPath -Environment $environment }
            catch { $failures += "IIS could not be read: $($_.Exception.Message)" }
        }
        if ($ExpectedVersion) {
            $releaseFile = if ($app) { Join-Path $app.physicalPathExpanded 'release.json' } else { $null }
            if (-not $releaseFile -or -not (Test-Path -LiteralPath $releaseFile)) { $failures += 'release.json not found in the folder IIS serves.' }
            else {
                $served = Read-OptionCJson -Path $releaseFile
                if ($served.version -ne $ExpectedVersion -or $served.component -ne $component.name) { $failures += "IIS serves $($served.component) $($served.version), expected $ExpectedVersion." }
                else { $checks += [pscustomobject]@{ check = 'served-version'; url = $null; success = $true; detail = "release.json $($served.version) commit $($served.commitSha)"; attempts = 1; elapsedMs = 0 } }
            }
        }
        if ($SinceUtc) {
            foreach ($problem in (Get-StartupErrors -Component $component -App $app -Environment $environment -Since ([datetime]$SinceUtc))) { $failures += $problem }
        }

        $results += [pscustomobject]@{ component = $name; success = ($failures.Count -eq 0); checks = $checks; failures = $failures }
    }
}
catch {
    $results += [pscustomobject]@{ component = '(health check)'; success = $false; checks = @(); failures = @($_.Exception.Message) }
}

foreach ($r in $results) {
    foreach ($c in $r.checks) { Write-DeploymentLog ("{0} {1} {2}" -f $c.check, $c.url, $c.detail) -Level ($(if ($c.success) { 'INFO' } else { 'WARN' })) -Component $r.component }
    foreach ($f in $r.failures) { Write-DeploymentLog $f -Level ERROR -Component $r.component }
    if ($r.success) { Write-DeploymentLog 'Healthy' -Level SUCCESS -Component $r.component }
}
if ($PassThru) { $results }
if (@($results | Where-Object { -not $_.success }).Count) { exit 1 }
exit 0
