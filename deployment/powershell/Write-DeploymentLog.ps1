<#
.SYNOPSIS
    Deployment audit log for OptionC: one text log and one JSON record per deployment.

.DESCRIPTION
    Dot-source this file to get the logging functions used by every deployment script:

        Start-DeploymentLog     creates  {LogRoot}\{yyyy-MM-dd}\deployment-{NNN}.log  (NNN = next free number of the day)
        Write-DeploymentLog     writes a timestamped, redacted line to the host and, once started, to the log file
        Complete-DeploymentLog  writes the final record  deployment-{NNN}.json  next to the log and a summary block

    Run it directly to append one line to an existing log file:

        .\Write-DeploymentLog.ps1 -AppendToLogFile D:\DeploymentLogs\OptionC\2026-11-16\deployment-001.log -AppendMessage "Manual note" -AppendLevel INFO

    Secrets are never written: Protect-LogText masks values that follow password, pwd, secret, token, key,
    connection string and similar names, and bearer tokens.

.NOTES
    Compatible with Windows PowerShell 5.1 and PowerShell 7+.
#>
[CmdletBinding()]
param(
    # Parameter names are prefixed so that dot-sourcing this file never overwrites a caller variable.
    [string] $AppendToLogFile,
    [string] $AppendMessage,
    [ValidateSet('DEBUG', 'INFO', 'WARN', 'ERROR', 'SUCCESS')]
    [string] $AppendLevel = 'INFO'
)

if (-not (Get-Variable -Name OptionCDeploymentLogContext -Scope Global -ErrorAction SilentlyContinue)) {
    $global:OptionCDeploymentLogContext = $null
}

function Protect-LogText {
    <# Masks secret-looking values in a line before it is written anywhere. #>
    param([AllowNull()][AllowEmptyString()][string] $Text)
    if ([string]::IsNullOrEmpty($Text)) { return $Text }
    $masked = $Text
    $masked = [regex]::Replace($masked, '(?i)\b(bearer)\s+[A-Za-z0-9\-\._~\+/]+=*', '$1 ***')
    $masked = [regex]::Replace($masked, '(?i)((?:password|passwd|pwd|secret|token|apikey|api[-_]?key|securitykey|connectionstring|connstring|auditlogdb|mpassword|client[-_]?secret)\s*["'']?\s*[:=]\s*["'']?)[^;"''\s,}]+', '$1***')
    $masked = [regex]::Replace($masked, '(?i)(gh[pousr]_)[A-Za-z0-9]{20,}', '$1***')
    return $masked
}

function Write-DeploymentLog {
    <# Writes one line to the host and, when a deployment log is started, to the log file. #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true, Position = 0)][AllowEmptyString()][string] $Message,
        [ValidateSet('DEBUG', 'INFO', 'WARN', 'ERROR', 'SUCCESS')][string] $Level = 'INFO',
        [string] $Component
    )
    $time = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ss.fffZ')
    $prefix = if ($Component) { "[$Component] " } else { '' }
    $line = '{0} [{1,-7}] {2}{3}' -f $time, $Level, $prefix, (Protect-LogText $Message)

    switch ($Level) {
        'ERROR'   { Write-Host $line -ForegroundColor Red }
        'WARN'    { Write-Host $line -ForegroundColor Yellow }
        'SUCCESS' { Write-Host $line -ForegroundColor Green }
        'DEBUG'   { Write-Verbose $line }
        default   { Write-Host $line }
    }
    if ($env:GITHUB_ACTIONS -eq 'true') {
        if ($Level -eq 'ERROR') { Write-Host "::error::$(Protect-LogText $Message)" }
        elseif ($Level -eq 'WARN') { Write-Host "::warning::$(Protect-LogText $Message)" }
    }
    if ($global:OptionCDeploymentLogContext -and $global:OptionCDeploymentLogContext.LogFile) {
        Add-Content -LiteralPath $global:OptionCDeploymentLogContext.LogFile -Value $line -Encoding UTF8
    }
}

function Start-DeploymentLog {
    <# Creates the dated folder and the next numbered log file, writes the header and returns the context. #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string] $LogRoot,
        [Parameter(Mandatory = $true)][string] $DeploymentId,
        [hashtable] $Header = @{}
    )
    $day = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')
    $folder = Join-Path $LogRoot $day
    if (-not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Path $folder -Force | Out-Null }

    $number = 1
    $existing = Get-ChildItem -LiteralPath $folder -Filter 'deployment-*.log' -File -ErrorAction SilentlyContinue
    foreach ($file in $existing) {
        if ($file.BaseName -match '^deployment-(\d+)$') {
            $n = [int]$Matches[1]
            if ($n -ge $number) { $number = $n + 1 }
        }
    }
    $name = 'deployment-{0:D3}' -f $number
    $logFile = Join-Path $folder "$name.log"
    New-Item -ItemType File -Path $logFile -Force | Out-Null

    $global:OptionCDeploymentLogContext = [pscustomobject]@{
        DeploymentId = $DeploymentId
        LogFile      = $logFile
        RecordFile   = Join-Path $folder "$name.json"
        StartedUtc   = (Get-Date).ToUniversalTime()
    }

    Write-DeploymentLog "==== OptionC deployment $DeploymentId ===="
    foreach ($key in ($Header.Keys | Sort-Object)) {
        Write-DeploymentLog ('{0}: {1}' -f $key, $Header[$key])
    }
    return $global:OptionCDeploymentLogContext
}

function Complete-DeploymentLog {
    <# Writes the final JSON record (secrets masked) and a summary block to the log. #>
    [CmdletBinding()]
    param([Parameter(Mandatory = $true)] $Record)
    if (-not $global:OptionCDeploymentLogContext) { return $null }
    $json = Protect-LogText ($Record | ConvertTo-Json -Depth 12)
    Set-Content -LiteralPath $global:OptionCDeploymentLogContext.RecordFile -Value $json -Encoding UTF8
    Write-DeploymentLog '==== Deployment summary ===='
    Write-DeploymentLog ("Status: {0}; rollback: {1}; components: {2}" -f $Record.status, $Record.rollbackStatus, (($Record.components | ForEach-Object { $_.name }) -join ', '))
    Write-DeploymentLog ("Record: {0}" -f $global:OptionCDeploymentLogContext.RecordFile)
    return $global:OptionCDeploymentLogContext.RecordFile
}

# Direct invocation (not dot-sourced): append one line to an existing log file.
if ($MyInvocation.InvocationName -ne '.' -and $MyInvocation.Line -notmatch '^\s*\.\s') {
    if ($AppendToLogFile -and $AppendMessage) {
        if (-not (Test-Path -LiteralPath $AppendToLogFile)) {
            Write-Error "Log file not found: $AppendToLogFile"
            exit 1
        }
        $global:OptionCDeploymentLogContext = [pscustomobject]@{ LogFile = $AppendToLogFile }
        Write-DeploymentLog -Message $AppendMessage -Level $AppendLevel
        $global:OptionCDeploymentLogContext = $null
        exit 0
    }
}
