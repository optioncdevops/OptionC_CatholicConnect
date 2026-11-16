<#
.SYNOPSIS
    Checks the API gateway and its routing to the backend services, using the gateway's existing endpoints only.

.DESCRIPTION
    1. GET {gateway.baseUrl}/ must answer 200 (the gateway start page, Program.cs MapGet("/")).
    2. For every backend API (default: all confirmed backend-api components, or -Services), GET
       {gateway.baseUrl}{health.gatewayPath} - for example /parish/swagger/docs.json - must answer 200 with JSON. The
       gateway strips the prefix and forwards to the service (GatewayServiceCatalog), so this proves the route, the
       upstream port in the gateway's own Live configuration and the service are all working together.
    Read-only. Exit 0 when every check passes, 1 otherwise.

.EXAMPLE
    ./Test-GatewayHealth.ps1
    ./Test-GatewayHealth.ps1 -Services api-parish,api-diocese
#>
[CmdletBinding()]
param(
    [string[]] $Services,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $EnvironmentConfig = (Join-Path $PSScriptRoot '../config/environment.json'),
    [string] $GatewayBaseUrl,
    [int] $Retries = -1,
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

$checks = @()
try {
    $modules = Get-OptionCModules -Path $ModulesConfig
    $environment = Get-OptionCEnvironment -Path $EnvironmentConfig
    $hc = $environment.healthCheck
    $tries = if ($Retries -ge 0) { $Retries } else { [int]$hc.retries }
    $base = if ($GatewayBaseUrl) { $GatewayBaseUrl } else { [string]$environment.gateway.baseUrl }
    if (-not $base) { throw 'environment.json gateway.baseUrl is not set.' }

    $root = Test-OptionCHttpEndpoint -Url (Join-OptionCUrl $base '/') -Retries $tries -DelaySeconds ([int]$hc.delaySeconds) -TimeoutSeconds ([int]$hc.timeoutSeconds)
    $checks += [pscustomobject]@{ target = 'gateway'; url = $root.url; success = $root.success; detail = $root.detail }

    $Services = @($Services | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $targets = if ($Services.Count) { @($Services | ForEach-Object { Get-OptionCComponent -Modules $modules -Name $_ }) }
               else { @($modules.components | Where-Object { $_.type -eq 'backend-api' -and $_.confirmed }) }
    foreach ($service in $targets) {
        $path = [string]$service.health.gatewayPath
        if (-not $path) { $checks += [pscustomobject]@{ target = $service.name; url = $null; success = $false; detail = 'health.gatewayPath is not set' }; continue }
        $r = Test-OptionCHttpEndpoint -Url (Join-OptionCUrl $base $path) -ExpectJson -Retries $tries -DelaySeconds ([int]$hc.delaySeconds) -TimeoutSeconds ([int]$hc.timeoutSeconds)
        $checks += [pscustomobject]@{ target = $service.name; url = $r.url; success = $r.success; detail = $r.detail }
    }
}
catch {
    $checks += [pscustomobject]@{ target = '(gateway check)'; url = $null; success = $false; detail = $_.Exception.Message }
}

foreach ($c in $checks) {
    $level = if ($c.success) { 'SUCCESS' } else { 'ERROR' }
    Write-DeploymentLog ("Gateway route {0}: {1} {2}" -f $c.target, $c.url, $c.detail) -Level $level -Component 'gateway'
}
$result = [pscustomobject]@{ success = (@($checks | Where-Object { -not $_.success }).Count -eq 0); checks = $checks }
if ($PassThru) { $result }
if (-not $result.success) { exit 1 }
exit 0
