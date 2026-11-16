<#
.SYNOPSIS
    Shared helpers of the OptionC deployment scripts (configuration, hashing, IIS through appcmd, HTTP checks, state).

.DESCRIPTION
    Dot-source this file; it dot-sources Write-DeploymentLog.ps1. IIS is read and changed only through appcmd.exe, which
    behaves the same in Windows PowerShell 5.1 and PowerShell 7 and needs no extra module. Nothing here changes IIS by
    itself: only Set-OptionCIISPhysicalPath and Invoke-OptionCAppPoolRecycle write, and only when called.

.NOTES
    Compatible with Windows PowerShell 5.1 and PowerShell 7+. The appcmd path can be overridden in environment.json
    (appcmdPath) or with the environment variable OPTIONC_APPCMD (used by the off-server test harness).
#>

Set-StrictMode -Version 1.0
. (Join-Path $PSScriptRoot 'Write-DeploymentLog.ps1')

$script:OptionCRequiredIISFields = @('siteName', 'applicationPath', 'appPoolName')

function Test-OptionCIsWindows {
    if (Get-Variable -Name IsWindows -ErrorAction SilentlyContinue) { return [bool]$IsWindows }
    return $true   # Windows PowerShell 5.1 only runs on Windows
}

function Get-OptionCRepositoryRoot {
    return (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
}

function Read-OptionCJson {
    param([Parameter(Mandatory = $true)][string] $Path)
    if (-not (Test-Path -LiteralPath $Path)) { throw "Configuration file not found: $Path" }
    try {
        return (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json)
    }
    catch {
        throw "Configuration file is not valid JSON: $Path ($($_.Exception.Message))"
    }
}

function Write-OptionCJson {
    param([Parameter(Mandatory = $true)] $Object, [Parameter(Mandatory = $true)][string] $Path)
    $folder = Split-Path -Parent $Path
    if ($folder -and -not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Path $folder -Force | Out-Null }
    $temp = "$Path.tmp"
    Set-Content -LiteralPath $temp -Value ($Object | ConvertTo-Json -Depth 12) -Encoding UTF8
    Move-Item -LiteralPath $temp -Destination $Path -Force
}

function Get-OptionCModules {
    param([string] $Path = (Join-Path $PSScriptRoot '../config/modules.json'))
    $config = Read-OptionCJson -Path $Path
    if ($config.schemaVersion -ne 1) { throw "modules.json schemaVersion $($config.schemaVersion) is not supported (expected 1)." }
    $names = @{}
    foreach ($component in $config.components) {
        if (-not $component.name) { throw 'modules.json: a component has no name.' }
        if ($names.ContainsKey($component.name)) { throw "modules.json: duplicate component name '$($component.name)'." }
        if ($component.type -notin @('backend-api', 'gateway', 'frontend')) { throw "modules.json: component '$($component.name)' has an unknown type '$($component.type)'." }
        $names[$component.name] = $true
    }
    return $config
}

function Get-OptionCEnvironment {
    param([string] $Path = (Join-Path $PSScriptRoot '../config/environment.json'))
    $config = Read-OptionCJson -Path $Path
    if ($config.schemaVersion -ne 1) { throw "environment.json schemaVersion $($config.schemaVersion) is not supported (expected 1)." }
    return $config
}

function Get-OptionCComponent {
    param([Parameter(Mandatory = $true)] $Modules, [Parameter(Mandatory = $true)][string] $Name)
    $component = $Modules.components | Where-Object { $_.name -eq $Name } | Select-Object -First 1
    if (-not $component) { throw "Unknown component '$Name'. Known: $(($Modules.components | ForEach-Object { $_.name }) -join ', ')" }
    return $component
}

function Get-OptionCComponentRoot {
    <# Folder that holds Releases\ and Shared\ of a component. #>
    param([Parameter(Mandatory = $true)] $Component)
    return [Environment]::ExpandEnvironmentVariables([string]$Component.deployment.directory)
}

function Get-OptionCStateRoot {
    param([Parameter(Mandatory = $true)] $Environment)
    $root = [Environment]::ExpandEnvironmentVariables([string]$Environment.deploymentRoot)
    return (Join-Path $root ([string]$Environment.stateDirectoryName))
}

function Get-OptionCUnconfirmedSettings {
    <# Lists every setting that must be confirmed before a component may be deployed. Empty list = deployable. #>
    param([Parameter(Mandatory = $true)] $Component, [Parameter(Mandatory = $true)] $Environment)
    $missing = New-Object System.Collections.Generic.List[string]
    if (-not $Component.confirmed) { $missing.Add("$($Component.name).confirmed is not true") }
    foreach ($field in $script:OptionCRequiredIISFields) {
        if ([string]::IsNullOrWhiteSpace([string]$Component.iis.$field)) { $missing.Add("$($Component.name).iis.$field") }
    }
    if (@($Component.iis.expectedBindings).Count -eq 0) { $missing.Add("$($Component.name).iis.expectedBindings (copy from the IIS inventory)") }
    if ([string]::IsNullOrWhiteSpace([string]$Component.deployment.directory)) { $missing.Add("$($Component.name).deployment.directory") }
    if ([string]::IsNullOrWhiteSpace([string]$Component.health.url)) { $missing.Add("$($Component.name).health.url") }
    if ([string]::IsNullOrWhiteSpace([string]$Environment.deploymentRoot)) { $missing.Add('environment.deploymentRoot') }
    if ([string]::IsNullOrWhiteSpace([string]$Environment.logRoot)) { $missing.Add('environment.logRoot') }
    if ($Component.type -ne 'frontend' -and [string]::IsNullOrWhiteSpace([string]$Environment.gateway.baseUrl)) { $missing.Add('environment.gateway.baseUrl') }
    return , $missing.ToArray()
}

function Get-OptionCFileSha256 {
    param([Parameter(Mandatory = $true)][string] $Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-OptionCStringSha256 {
    param([Parameter(Mandatory = $true)][AllowEmptyString()][string] $Text)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Text))
        return (($bytes | ForEach-Object { $_.ToString('x2') }) -join '')
    }
    finally { $sha.Dispose() }
}

function Initialize-OptionCZip {
    if (-not ('System.IO.Compression.ZipFile' -as [type])) {
        Add-Type -AssemblyName System.IO.Compression
        Add-Type -AssemblyName System.IO.Compression.FileSystem
    }
}

function Get-OptionCZipEntries {
    param([Parameter(Mandatory = $true)][string] $Path)
    Initialize-OptionCZip
    $zip = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try { return @($zip.Entries | ForEach-Object { $_.FullName.Replace('\', '/') }) }
    finally { $zip.Dispose() }
}

function Test-OptionCZipEntrySafe {
    <# Rejects absolute paths and parent traversal (zip slip). #>
    param([Parameter(Mandatory = $true)][string] $EntryName)
    if ($EntryName -match '^[A-Za-z]:' -or $EntryName.StartsWith('/')) { return $false }
    foreach ($part in $EntryName.Split('/')) { if ($part -eq '..') { return $false } }
    return $true
}

function Expand-OptionCZip {
    param([Parameter(Mandatory = $true)][string] $Path, [Parameter(Mandatory = $true)][string] $Destination)
    foreach ($entry in (Get-OptionCZipEntries -Path $Path)) {
        if (-not (Test-OptionCZipEntrySafe -EntryName $entry)) { throw "Unsafe path in artifact ${Path}: $entry" }
    }
    Initialize-OptionCZip
    [System.IO.Compression.ZipFile]::ExtractToDirectory($Path, $Destination)
}

function Test-OptionCRequiredFiles {
    <# Returns the required entries (file or folder ending in '/') that are missing under Root or in a zip entry list. #>
    param([string] $Root, [string[]] $ZipEntries, [string[]] $Required)
    $missing = @()
    foreach ($item in @($Required)) {
        if (-not $item) { continue }
        $isFolder = $item.EndsWith('/')
        if ($ZipEntries) {
            if ($isFolder) { $found = @($ZipEntries | Where-Object { $_.StartsWith($item) -and $_ -ne $item }).Count -gt 0 }
            else { $found = $ZipEntries -contains $item }
        }
        else {
            $full = Join-Path $Root $item.TrimEnd('/')
            if ($isFolder) { $found = (Test-Path -LiteralPath $full -PathType Container) -and @(Get-ChildItem -LiteralPath $full -Recurse -File -ErrorAction SilentlyContinue).Count -gt 0 }
            else { $found = Test-Path -LiteralPath $full -PathType Leaf }
        }
        if (-not $found) { $missing += $item }
    }
    return , $missing
}

# ---------------------------------------------------------------------------------------------------------------
# IIS (appcmd)
# ---------------------------------------------------------------------------------------------------------------

function Get-OptionCAppCmdPath {
    param($Environment)
    if ($env:OPTIONC_APPCMD) { return $env:OPTIONC_APPCMD }
    $configured = '%windir%\System32\inetsrv\appcmd.exe'
    if ($Environment -and $Environment.appcmdPath) { $configured = [string]$Environment.appcmdPath }
    $path = [Environment]::ExpandEnvironmentVariables($configured)
    if (-not (Test-Path -LiteralPath $path)) { throw "appcmd.exe not found at '$path'. Is IIS installed on this server?" }
    return $path
}

function Invoke-OptionCAppCmd {
    <# Runs appcmd and returns its output as one string; throws on a non-zero exit code. Never logs the output. #>
    param([Parameter(Mandatory = $true)][string[]] $Arguments, $Environment, [switch] $AllowNotFound)
    $appcmd = Get-OptionCAppCmdPath -Environment $Environment
    $output = & $appcmd @Arguments 2>&1 | Out-String
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        if ($AllowNotFound -and $output -match '(?i)ERROR \( message:.*(not found|Cannot find)') { return $null }
        $first = ($output -split "`r?`n" | Where-Object { $_ } | Select-Object -First 1)
        throw "appcmd $($Arguments[0]) $($Arguments[1]) failed (exit $code): $(Protect-LogText $first)"
    }
    return $output
}

function ConvertFrom-OptionCAppCmdXml {
    param([AllowNull()][string] $Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    $start = $Text.IndexOf('<?xml')
    if ($start -lt 0) { $start = $Text.IndexOf('<appcmd') }
    if ($start -lt 0) { return $null }
    return [xml]$Text.Substring($start)
}

function Get-OptionCIISSite {
    <# Returns the site name, id, state, bindings and applications (path, pool, root physical path) or $null. #>
    param([Parameter(Mandatory = $true)][string] $SiteName, $Environment)
    $xml = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'site', $SiteName, '/config:*', '/xml') -Environment $Environment -AllowNotFound)
    if (-not $xml -or -not $xml.appcmd.SITE) { return $null }
    $siteNode = @($xml.appcmd.SITE)[0]
    $site = $siteNode.site
    $bindings = @()
    foreach ($b in @($site.bindings.binding)) {
        if (-not $b) { continue }
        $bindings += [pscustomobject]@{ protocol = [string]$b.protocol; bindingInformation = [string]$b.bindingInformation; sslFlags = [string]$b.sslFlags }
    }
    $apps = @()
    foreach ($app in @($site.application)) {
        if (-not $app) { continue }
        $rootVdir = @($app.virtualDirectory) | Where-Object { $_.path -eq '/' } | Select-Object -First 1
        $pool = [string]$app.applicationPool
        if (-not $pool -and $site.applicationDefaults) { $pool = [string]$site.applicationDefaults.applicationPool }
        $apps += [pscustomobject]@{
            path            = [string]$app.path
            applicationPool = $pool
            physicalPath    = if ($rootVdir) { [string]$rootVdir.physicalPath } else { $null }
        }
    }
    return [pscustomobject]@{
        name         = [string]$siteNode.'SITE.NAME'
        id           = [string]$siteNode.'SITE.ID'
        state        = [string]$siteNode.state
        bindings     = $bindings
        applications = $apps
    }
}

function Get-OptionCIISApplication {
    param([Parameter(Mandatory = $true)][string] $SiteName, [string] $ApplicationPath = '/', $Environment)
    $site = Get-OptionCIISSite -SiteName $SiteName -Environment $Environment
    if (-not $site) { return $null }
    $app = $site.applications | Where-Object { $_.path -eq $ApplicationPath } | Select-Object -First 1
    if (-not $app) { return $null }
    return [pscustomobject]@{
        siteName             = $site.name
        siteState            = $site.state
        bindings             = $site.bindings
        applicationPath      = $app.path
        applicationPool      = $app.applicationPool
        physicalPath         = $app.physicalPath
        physicalPathExpanded = [Environment]::ExpandEnvironmentVariables([string]$app.physicalPath)
    }
}

function Get-OptionCAppPool {
    <# Name, state, runtime, pipeline and identity of a pool. The password attribute is never read out. #>
    param([Parameter(Mandatory = $true)][string] $Name, $Environment)
    $xml = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'apppool', $Name, '/config:*', '/xml') -Environment $Environment -AllowNotFound)
    if (-not $xml -or -not $xml.appcmd.APPPOOL) { return $null }
    $node = @($xml.appcmd.APPPOOL)[0]
    $add = $node.add
    $identityType = 'ApplicationPoolIdentity'
    $userName = ''
    if ($add -and $add.processModel) {
        if ($add.processModel.identityType) { $identityType = [string]$add.processModel.identityType }
        if ($add.processModel.userName) { $userName = [string]$add.processModel.userName }
    }
    return [pscustomobject]@{
        name                  = [string]$node.'APPPOOL.NAME'
        state                 = [string]$node.state
        managedRuntimeVersion = [string]$node.RuntimeVersion
        pipelineMode          = [string]$node.PipelineMode
        identityType          = $identityType
        userName              = $userName
    }
}

function Get-OptionCAppsInPool {
    param([Parameter(Mandatory = $true)][string] $PoolName, $Environment)
    $xml = ConvertFrom-OptionCAppCmdXml (Invoke-OptionCAppCmd -Arguments @('list', 'app', "/apppool.name:$PoolName", '/xml') -Environment $Environment)
    if (-not $xml -or -not $xml.appcmd.APP) { return @() }
    return @(@($xml.appcmd.APP) | ForEach-Object { [string]$_.'APP.NAME' })
}

function Get-OptionCVdirIdentifier {
    param([Parameter(Mandatory = $true)][string] $SiteName, [string] $ApplicationPath = '/')
    $app = $ApplicationPath.TrimEnd('/')
    return "$SiteName$app/"
}

function Set-OptionCIISPhysicalPath {
    <# Points the root virtual directory of one IIS application at a new folder. Changes nothing else. #>
    param(
        [Parameter(Mandatory = $true)][string] $SiteName,
        [string] $ApplicationPath = '/',
        [Parameter(Mandatory = $true)][string] $PhysicalPath,
        $Environment
    )
    if (-not (Test-Path -LiteralPath ([Environment]::ExpandEnvironmentVariables($PhysicalPath)) -PathType Container)) {
        throw "Refusing to point IIS at a folder that does not exist: $PhysicalPath"
    }
    $vdir = Get-OptionCVdirIdentifier -SiteName $SiteName -ApplicationPath $ApplicationPath
    Invoke-OptionCAppCmd -Arguments @('set', 'vdir', $vdir, "/physicalPath:$PhysicalPath") -Environment $Environment | Out-Null
    $after = Get-OptionCIISApplication -SiteName $SiteName -ApplicationPath $ApplicationPath -Environment $Environment
    if (-not $after -or $after.physicalPath -ne $PhysicalPath) {
        throw "IIS physical path of $vdir did not change to $PhysicalPath (now '$($after.physicalPath)')."
    }
}

function Invoke-OptionCAppPoolRecycle {
    param([Parameter(Mandatory = $true)][string] $PoolName, $Environment)
    $pool = Get-OptionCAppPool -Name $PoolName -Environment $Environment
    if (-not $pool) { throw "Application pool '$PoolName' not found." }
    if ($pool.state -ne 'Started') {
        Write-DeploymentLog "Application pool '$PoolName' is '$($pool.state)'; not recycled (it was not running before the deployment)." -Level WARN
        return $false
    }
    Invoke-OptionCAppCmd -Arguments @('recycle', 'apppool', "/apppool.name:$PoolName") -Environment $Environment | Out-Null
    return $true
}

function Resolve-OptionCPoolAccount {
    <# Windows account that a pool runs as, for file permissions. $null for LocalSystem (already full access). #>
    param([Parameter(Mandatory = $true)] $Pool)
    switch ($Pool.identityType) {
        'ApplicationPoolIdentity' { return "IIS AppPool\$($Pool.name)" }
        'NetworkService'          { return 'NT AUTHORITY\NETWORK SERVICE' }
        'LocalService'            { return 'NT AUTHORITY\LOCAL SERVICE' }
        'SpecificUser'            { return $Pool.userName }
        default                   { return $null }
    }
}

function Grant-OptionCFolderAccess {
    <# Grants the pool account read/execute (or modify) on a folder tree with icacls. Windows only. #>
    param([Parameter(Mandatory = $true)][string] $Path, [Parameter(Mandatory = $true)][string] $Account, [ValidateSet('RX', 'M')][string] $Rights = 'RX')
    if (-not (Test-OptionCIsWindows)) {
        Write-DeploymentLog "Not on Windows: skipped granting $Rights to $Account on $Path (test mode)." -Level WARN
        return
    }
    $output = & icacls.exe $Path /grant "${Account}:(OI)(CI)$Rights" /T /C /Q 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { throw "icacls failed to grant $Rights to $Account on ${Path}: $output" }
}

function New-OptionCJunction {
    <# Creates a directory junction (Windows) or symbolic link (test mode) from Path to Target. #>
    param([Parameter(Mandatory = $true)][string] $Path, [Parameter(Mandatory = $true)][string] $Target)
    if (-not (Test-Path -LiteralPath $Target)) { New-Item -ItemType Directory -Path $Target -Force | Out-Null }
    if (Test-Path -LiteralPath $Path) { throw "Cannot create the link ${Path}: the path already exists in the release." }
    if (Test-OptionCIsWindows) { New-Item -ItemType Junction -Path $Path -Target $Target | Out-Null }
    else { New-Item -ItemType SymbolicLink -Path $Path -Target $Target | Out-Null }
}

# ---------------------------------------------------------------------------------------------------------------
# HTTP checks
# ---------------------------------------------------------------------------------------------------------------

function Initialize-OptionCHttp {
    if (-not ('System.Net.Http.HttpClient' -as [type])) { Add-Type -AssemblyName System.Net.Http }
    if (-not (Get-Variable -Name OptionCHttpClient -Scope Script -ErrorAction SilentlyContinue) -or -not $script:OptionCHttpClient) {
        $handler = New-Object System.Net.Http.HttpClientHandler
        $handler.AllowAutoRedirect = $false
        $script:OptionCHttpClient = New-Object System.Net.Http.HttpClient($handler)
        $script:OptionCHttpClient.DefaultRequestHeaders.UserAgent.ParseAdd('OptionC-Deployment-HealthCheck/1.0')
    }
}

function Invoke-OptionCHttpGet {
    <# One GET; returns status code, body (first 1 MB) and elapsed time. Never throws for HTTP errors. #>
    param([Parameter(Mandatory = $true)][string] $Url, [int] $TimeoutSeconds = 15)
    Initialize-OptionCHttp
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $cts = New-Object System.Threading.CancellationTokenSource([TimeSpan]::FromSeconds($TimeoutSeconds))
    try {
        $response = $script:OptionCHttpClient.GetAsync($Url, $cts.Token).GetAwaiter().GetResult()
        $body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        if ($body.Length -gt 1048576) { $body = $body.Substring(0, 1048576) }
        return [pscustomobject]@{ url = $Url; statusCode = [int]$response.StatusCode; body = $body; error = $null; elapsedMs = $watch.ElapsedMilliseconds }
    }
    catch {
        $message = $_.Exception.Message
        if ($_.Exception.InnerException) { $message = $_.Exception.InnerException.Message }
        return [pscustomobject]@{ url = $Url; statusCode = 0; body = $null; error = $message; elapsedMs = $watch.ElapsedMilliseconds }
    }
    finally { $cts.Dispose() }
}

function Test-OptionCHttpEndpoint {
    <#
        GET with retries until the expected status (and, when given, the expected content or valid JSON) is seen.
        Returns a result object: success, url, statusCode, attempts, elapsedMs, detail.
    #>
    param(
        [Parameter(Mandatory = $true)][string] $Url,
        [int] $ExpectStatus = 200,
        [string] $ExpectContent,
        [switch] $ExpectJson,
        [int] $Retries = 10,
        [int] $DelaySeconds = 6,
        [int] $TimeoutSeconds = 15
    )
    $last = $null
    $detail = ''
    for ($attempt = 1; $attempt -le [Math]::Max(1, $Retries); $attempt++) {
        $last = Invoke-OptionCHttpGet -Url $Url -TimeoutSeconds $TimeoutSeconds
        $ok = ($last.statusCode -eq $ExpectStatus)
        $detail = if ($last.error) { $last.error } else { "HTTP $($last.statusCode)" }
        if ($ok -and $ExpectContent -and ($null -eq $last.body -or $last.body.IndexOf($ExpectContent, [StringComparison]::OrdinalIgnoreCase) -lt 0)) {
            $ok = $false; $detail = "HTTP $($last.statusCode) but the response does not contain the expected content"
        }
        if ($ok -and $ExpectJson) {
            try { $null = $last.body | ConvertFrom-Json -ErrorAction Stop }
            catch { $ok = $false; $detail = "HTTP $($last.statusCode) but the response is not valid JSON" }
        }
        if ($ok) {
            return [pscustomobject]@{ success = $true; url = $Url; statusCode = $last.statusCode; attempts = $attempt; elapsedMs = $last.elapsedMs; detail = $detail; body = $last.body }
        }
        if ($attempt -lt $Retries) { Start-Sleep -Seconds $DelaySeconds }
    }
    return [pscustomobject]@{ success = $false; url = $Url; statusCode = $last.statusCode; attempts = $Retries; elapsedMs = $last.elapsedMs; detail = $detail; body = $null }
}

function Join-OptionCUrl {
    param([Parameter(Mandatory = $true)][string] $Base, [Parameter(Mandatory = $true)][string] $Path)
    return $Base.TrimEnd('/') + '/' + $Path.TrimStart('/')
}

# ---------------------------------------------------------------------------------------------------------------
# Deployment state ({deploymentRoot}\_state\deployed.json)
# ---------------------------------------------------------------------------------------------------------------

function Get-OptionCDeployedState {
    param([Parameter(Mandatory = $true)] $Environment)
    $file = Join-Path (Get-OptionCStateRoot -Environment $Environment) 'deployed.json'
    if (-not (Test-Path -LiteralPath $file)) { return [pscustomobject]@{ components = [pscustomobject]@{} } }
    return Read-OptionCJson -Path $file
}

function Set-OptionCDeployedComponent {
    <# Records the active release of one component and keeps the previous entries as history (last 20). #>
    param([Parameter(Mandatory = $true)] $Environment, [Parameter(Mandatory = $true)][string] $Name, [Parameter(Mandatory = $true)] $Entry)
    $stateRoot = Get-OptionCStateRoot -Environment $Environment
    $file = Join-Path $stateRoot 'deployed.json'
    $state = Get-OptionCDeployedState -Environment $Environment
    $current = $null
    if ($state.components.PSObject.Properties[$Name]) { $current = $state.components.$Name }
    $history = @()
    if ($current) {
        if ($current.PSObject.Properties['history']) { $history = @($current.history) }
        $snapshot = $current.PSObject.Copy()
        if ($snapshot.PSObject.Properties['history']) { $snapshot.PSObject.Properties.Remove('history') }
        $history = @($snapshot) + $history | Select-Object -First 20
    }
    $Entry | Add-Member -NotePropertyName history -NotePropertyValue @($history) -Force
    if ($state.components.PSObject.Properties[$Name]) { $state.components.$Name = $Entry }
    else { $state.components | Add-Member -NotePropertyName $Name -NotePropertyValue $Entry }
    Write-OptionCJson -Object $state -Path $file
}
