<#
.SYNOPSIS
    Read-only inventory of the IIS server, with secrets redacted, and a proposed component map for modules.json.

.DESCRIPTION
    Collects, without changing anything:
      - every site: id, state, bindings (protocol, IP, port, host name; HTTPS certificate thumbprint, subject and expiry
        from the certificate store - never a private key), applications, virtual directories, physical paths
      - every application pool: state, .NET CLR version, pipeline mode, identity type and user name (never the
        password), start mode, the applications it hosts (shared pools are flagged)
      - for each physical path: the CatholicConnect *.dll / index.html found there (to recognise the component), the
        web.config essentials (ASP.NET Core module, hosting model, process path, environment variable NAMES only,
        rewrite rule names), the "Environment" value of appsettings.json, the appsettings files present, the
        presence of serilogs/ and release.json, and the access rules (identity and rights) on the folder
      - server facts: Windows version, IIS modules (AspNetCoreModuleV2, RewriteModule), ASP.NET Core runtimes,
        PowerShell version, free disk space, any GitHub Actions runner service
    and writes:
      iis-inventory.json         the full inventory
      iis-inventory.md           a readable summary to review
      modules.discovered.json    for each component of modules.json that was recognised on the server: site,
                                 application path, pool, bindings, physical path and proposed health URL. These are
                                 proposals; copy them into modules.json only after checking them, then set
                                 "confirmed": true.

    Connection strings, passwords, keys and tokens are never read out: web.config environment variables and
    appsettings files are reported by name only (only the top-level "Environment" value of appsettings.json is read).

    Run as an account that can read the IIS configuration (an administrator), once before the first deployment and
    again after any IIS change. Review the output before sharing it.

.EXAMPLE
    .\Export-IISInventory.ps1 -OutputDirectory D:\DeploymentLogs\OptionC\inventory
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $OutputDirectory,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [switch] $SkipAcl
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

function Get-CertificateInfo {
    param([string] $Binding)
    # "IP:port:host" -> look up the certificate bound with netsh (read-only)
    $parts = $Binding -split ':'
    $port = $parts[1]
    $hostName = if ($parts.Count -gt 2) { $parts[2] } else { '' }
    $key = if ($hostName) { "hostnameport=${hostName}:$port" } else { "ipport=0.0.0.0:$port" }
    $text = & netsh http show sslcert $key 2>$null | Out-String
    if ($text -match 'Certificate Hash\s*:\s*([0-9a-fA-F]+)') {
        $thumb = $Matches[1].ToUpperInvariant()
        $cert = Get-ChildItem -Path Cert:\LocalMachine -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.Thumbprint -eq $thumb } | Select-Object -First 1
        return [pscustomobject]@{
            thumbprint = $thumb
            subject    = if ($cert) { $cert.Subject } else { $null }
            notAfter   = if ($cert) { $cert.NotAfter.ToString('yyyy-MM-dd') } else { $null }
            store      = if ($cert) { $cert.PSParentPath -replace '^.*::', '' } else { $null }
        }
    }
    return $null
}

function Get-FolderFacts {
    param([string] $Path)
    $facts = [ordered]@{ exists = $false }
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Container)) { return [pscustomobject]$facts }
    $facts.exists = $true
    $facts.catholicConnectAssemblies = @(Get-ChildItem -LiteralPath $Path -Filter 'CatholicConnect.*.dll' -File -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
    $facts.hasIndexHtml = Test-Path -LiteralPath (Join-Path $Path 'index.html')
    $facts.indexTitle = $null
    if ($facts.hasIndexHtml -and ((Get-Content -LiteralPath (Join-Path $Path 'index.html') -Raw) -match '<title>([^<]+)</title>')) { $facts.indexTitle = $Matches[1].Trim() }
    $facts.hasAssetsFolder = Test-Path -LiteralPath (Join-Path $Path 'assets')
    $facts.appsettingsFiles = @(Get-ChildItem -LiteralPath $Path -Filter 'appsettings*.json' -File -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
    $facts.hasSerilogs = Test-Path -LiteralPath (Join-Path $Path 'serilogs')
    $facts.hasReleaseJson = Test-Path -LiteralPath (Join-Path $Path 'release.json')
    $facts.isLink = [bool](Get-Item -LiteralPath $Path -Force).LinkType
    $appsettings = Join-Path $Path 'appsettings.json'
    if (Test-Path -LiteralPath $appsettings) {
        try {
            $json = Get-Content -LiteralPath $appsettings -Raw | ConvertFrom-Json
            $facts.appsettingsEnvironment = if ($json.PSObject.Properties['Environment']) { [string]$json.Environment } else { $null }
        }
        catch { $facts.appsettingsEnvironment = '(unreadable JSON)' }
    }
    $webConfig = Join-Path $Path 'web.config'
    if (Test-Path -LiteralPath $webConfig) {
        try {
            $xml = [xml](Get-Content -LiteralPath $webConfig -Raw)
            $aspNetCore = $xml.SelectSingleNode('//aspNetCore')
            $facts.webConfig = [pscustomobject]@{
                aspNetCoreModule     = [bool]($xml.SelectSingleNode('//handlers/add[@modules="AspNetCoreModuleV2"]'))
                processPath          = if ($aspNetCore) { $aspNetCore.GetAttribute('processPath') } else { $null }
                arguments            = if ($aspNetCore) { $aspNetCore.GetAttribute('arguments') } else { $null }
                hostingModel         = if ($aspNetCore) { $aspNetCore.GetAttribute('hostingModel') } else { $null }
                stdoutLogEnabled     = if ($aspNetCore) { $aspNetCore.GetAttribute('stdoutLogEnabled') } else { $null }
                environmentVariables = @($xml.SelectNodes('//aspNetCore/environmentVariables/environmentVariable') | ForEach-Object { $_.GetAttribute('name') })
                rewriteRules         = @($xml.SelectNodes('//rewrite/rules/rule') | ForEach-Object { $_.GetAttribute('name') })
            }
        }
        catch { $facts.webConfig = '(unreadable XML)' }
    }
    if (-not $SkipAcl -and (Test-OptionCIsWindows)) {
        try {
            $facts.access = @((Get-Acl -LiteralPath $Path).Access | ForEach-Object { '{0}: {1} {2}{3}' -f $_.IdentityReference, $_.AccessControlType, $_.FileSystemRights, $(if ($_.IsInherited) { ' (inherited)' } else { '' }) })
        }
        catch { $facts.access = "(not readable: $($_.Exception.Message))" }
    }
    return [pscustomobject]$facts
}

try {
    if (-not (Test-Path -LiteralPath $OutputDirectory)) { New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null }
    $modules = $null
    if (Test-Path -LiteralPath $ModulesConfig) { $modules = Get-OptionCModules -Path $ModulesConfig }

    Write-DeploymentLog 'Reading IIS configuration (read-only)...'
    $sitesXml = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'site', '/xml'))
    $siteNames = @(@($sitesXml.appcmd.SITE) | Where-Object { $_ } | ForEach-Object { [string]$_.'SITE.NAME' })
    $poolsXml = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'apppool', '/xml'))
    $poolNames = @(@($poolsXml.appcmd.APPPOOL) | Where-Object { $_ } | ForEach-Object { [string]$_.'APPPOOL.NAME' })

    $pools = @{}
    foreach ($name in $poolNames) {
        $p = Get-OptionCAppPool -Name $name
        $pools[$name] = [pscustomobject]@{
            name = $p.name; state = $p.state; managedRuntimeVersion = $p.managedRuntimeVersion; pipelineMode = $p.pipelineMode
            identityType = $p.identityType; userName = $p.userName; applications = @(Get-OptionCAppsInPool -PoolName $name)
        }
    }

    $sites = @()
    foreach ($name in $siteNames) {
        $site = Get-OptionCIISSite -SiteName $name
        $bindings = @()
        foreach ($b in $site.bindings) {
            $parts = $b.bindingInformation -split ':'
            $bindings += [pscustomobject]@{
                protocol           = $b.protocol
                bindingInformation = $b.bindingInformation
                ip                 = $parts[0]
                port               = if ($parts.Count -gt 1) { $parts[1] } else { $null }
                host               = if ($parts.Count -gt 2) { $parts[2] } else { $null }
                sslFlags           = $b.sslFlags
                certificate        = if ($b.protocol -eq 'https' -and (Test-OptionCIsWindows)) { Get-CertificateInfo -Binding $b.bindingInformation } else { $null }
            }
        }
        $apps = @()
        foreach ($a in $site.applications) {
            $expanded = [Environment]::ExpandEnvironmentVariables([string]$a.physicalPath)
            $apps += [pscustomobject]@{
                path            = $a.path
                applicationPool = $a.applicationPool
                physicalPath    = $a.physicalPath
                folder          = Get-FolderFacts -Path $expanded
            }
        }
        $sites += [pscustomobject]@{ name = $site.name; id = $site.id; state = $site.state; bindings = $bindings; applications = $apps }
    }

    $iisModules = @()
    try {
        $mx = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'module', '/xml'))
        $iisModules = @(@($mx.appcmd.MODULE) | Where-Object { $_ } | ForEach-Object { [string]$_.'MODULE.NAME' })
    }
    catch { $iisModules = @("(not readable: $($_.Exception.Message))") }
    $runtimes = @()
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($dotnet) { $runtimes = @(& dotnet --list-runtimes 2>$null) }
    $runnerServices = @()
    if (Test-OptionCIsWindows) {
        $runnerServices = @(Get-CimInstance Win32_Service -Filter "Name LIKE 'actions.runner.%'" -ErrorAction SilentlyContinue | ForEach-Object { [pscustomobject]@{ name = $_.Name; state = $_.State; startName = $_.StartName; path = $_.PathName } })
    }
    $drives = @([IO.DriveInfo]::GetDrives() | Where-Object { $_.IsReady -and $_.DriveType -eq 'Fixed' } | ForEach-Object { [pscustomobject]@{ name = $_.Name; freeGB = [Math]::Round($_.AvailableFreeSpace / 1GB, 1); totalGB = [Math]::Round($_.TotalSize / 1GB, 1) } })

    $inventory = [pscustomobject]@{
        generatedUtc      = (Get-Date).ToUniversalTime().ToString('o')
        machine           = [Environment]::MachineName
        os                = [Environment]::OSVersion.VersionString
        powershell        = $PSVersionTable.PSVersion.ToString()
        iisModules        = $iisModules
        aspNetCoreRuntimes = @($runtimes | Where-Object { $_ -like 'Microsoft.AspNetCore.App*' })
        runnerServices    = $runnerServices
        drives            = $drives
        sites             = $sites
        appPools          = @($pools.Values | Sort-Object name)
    }
    $inventoryJson = Protect-LogText ($inventory | ConvertTo-Json -Depth 10)
    Set-Content -LiteralPath (Join-Path $OutputDirectory 'iis-inventory.json') -Value $inventoryJson -Encoding UTF8

    # Proposed component map: match the folder content to the components of modules.json
    $discovered = @()
    if ($modules) {
        foreach ($site in $sites) {
            foreach ($app in $site.applications) {
                $f = $app.folder
                if (-not $f.exists) { continue }
                $match = $null
                foreach ($c in $modules.components) {
                    if ($c.type -ne 'frontend') {
                        $dll = @($c.artifact.requiredFiles | Where-Object { $_ -like '*.dll' })[0]
                        if ($f.catholicConnectAssemblies -contains $dll) { $match = $c; break }
                    }
                    elseif ($f.indexTitle -and $c.artifact.PSObject.Properties['indexTitle'] -and $f.indexTitle -eq $c.artifact.indexTitle) { $match = $c; break }
                }
                $httpPort = @($site.bindings | Where-Object { $_.protocol -eq 'http' } | ForEach-Object { $_.port }) | Select-Object -First 1
                $proposedHealth = $null
                if ($match -and $match.type -eq 'backend-api' -and $httpPort) { $proposedHealth = "http://localhost:$httpPort/swagger/docs.json" }
                if ($match -and $match.type -eq 'gateway' -and $httpPort) { $proposedHealth = "http://localhost:$httpPort/" }
                if ($match -and $match.type -eq 'frontend') {
                    $public = @($site.bindings | Where-Object { $_.protocol -eq 'https' -and $_.host } | Select-Object -First 1)
                    if ($public) { $proposedHealth = "https://$($public[0].host)/" } elseif ($httpPort) { $proposedHealth = "http://localhost:$httpPort/" }
                }
                $discovered += [pscustomobject]@{
                    component        = if ($match) { $match.name } elseif ($f.hasIndexHtml) { '(index.html with an unknown title)' } else { '(not recognised)' }
                    siteName         = $site.name
                    applicationPath  = $app.path
                    appPoolName      = $app.applicationPool
                    poolShared       = (@($pools[$app.applicationPool].applications).Count -gt 1)
                    expectedBindings = @($site.bindings | ForEach-Object { [pscustomobject]@{ protocol = $_.protocol; bindingInformation = $_.bindingInformation } })
                    physicalPath     = $app.physicalPath
                    proposedHealthUrl = $proposedHealth
                    appsettingsEnvironment = if ($f.PSObject.Properties['appsettingsEnvironment']) { $f.appsettingsEnvironment } else { $null }
                }
            }
        }
        Write-OptionCJson -Object ([pscustomobject]@{ comment = 'Proposals from Export-IISInventory.ps1. Check each value, copy it into modules.json, then set confirmed=true.'; generatedUtc = $inventory.generatedUtc; components = $discovered }) -Path (Join-Path $OutputDirectory 'modules.discovered.json')
    }

    # Readable summary
    $md = @("# IIS inventory - $($inventory.machine)", '', "Generated $($inventory.generatedUtc) (read-only; secrets are not read).", '',
        "- OS: $($inventory.os)", "- PowerShell: $($inventory.powershell)",
        "- AspNetCoreModuleV2: $(if ($iisModules -contains 'AspNetCoreModuleV2') { 'installed' } else { 'NOT FOUND' })",
        "- URL Rewrite: $(if ($iisModules -contains 'RewriteModule') { 'installed' } else { 'NOT FOUND' })",
        "- ASP.NET Core runtimes: $(if ($inventory.aspNetCoreRuntimes.Count) { $inventory.aspNetCoreRuntimes -join '; ' } else { 'none found (dotnet not on PATH?)' })",
        "- Runner services: $(if ($runnerServices.Count) { ($runnerServices | ForEach-Object { "$($_.name) ($($_.state), runs as $($_.startName))" }) -join '; ' } else { 'none' })", '',
        '## Sites', '', '| Site | State | Bindings | App | Pool | Physical path | Recognised as |', '|---|---|---|---|---|---|---|')
    foreach ($site in $sites) {
        foreach ($app in $site.applications) {
            $d = $discovered | Where-Object { $_.siteName -eq $site.name -and $_.applicationPath -eq $app.path } | Select-Object -First 1
            $md += "| $($site.name) | $($site.state) | $(($site.bindings | ForEach-Object { "$($_.protocol) $($_.bindingInformation)" }) -join '<br>') | $($app.path) | $($app.applicationPool) | $($app.physicalPath) | $(if ($d) { $d.component } else { '' }) |"
        }
    }
    $md += @('', '## Application pools', '', '| Pool | State | CLR | Pipeline | Identity | Applications |', '|---|---|---|---|---|---|')
    foreach ($p in ($pools.Values | Sort-Object name)) {
        $identity = if ($p.identityType -eq 'SpecificUser') { "SpecificUser ($($p.userName))" } else { $p.identityType }
        $md += "| $($p.name) | $($p.state) | $($p.managedRuntimeVersion) | $($p.pipelineMode) | $identity | $($p.applications -join ', ') |"
    }
    Set-Content -LiteralPath (Join-Path $OutputDirectory 'iis-inventory.md') -Value (Protect-LogText ($md -join "`r`n")) -Encoding UTF8

    Write-DeploymentLog "Inventory written to $OutputDirectory (iis-inventory.json, iis-inventory.md, modules.discovered.json). Nothing was changed." -Level SUCCESS
    exit 0
}
catch {
    Write-DeploymentLog "Inventory failed: $($_.Exception.Message)" -Level ERROR
    exit 1
}
