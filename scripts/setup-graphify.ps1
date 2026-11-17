<#
.SYNOPSIS
    Installs the pinned Graphify tool and builds or refreshes the local code graph (graphify-out/graph.json).

.DESCRIPTION
    The graph is a navigation aid for Claude Code and developers (Doc/Tooling/Graphify.md). It is built from the
    source in this clone with "graphify extract . --code-only": local, offline, no API key, no model call.
    It is written to graphify-out/, which Git ignores. This script never runs git add, commit or push and never
    changes a setting outside graphify-out/ and the uv tool environment.

    What is indexed is decided by .graphifyignore (tests, documents, configuration with secrets, duplicated
    frontend code and one-time database scripts are not).

.PARAMETER Status
    Only report: tool version, graph age and how many commits (and uncommitted files) it is behind. Changes nothing.

.PARAMETER Refresh
    Rebuild when the graph is missing or behind the current commit. A graph that is current is left alone.

.PARAMETER Rebuild
    Always rebuild from scratch (full re-scan, no cache).

.EXAMPLE
    .\scripts\setup-graphify.ps1            # install if needed, build if there is no graph
    .\scripts\setup-graphify.ps1 -Status
    .\scripts\setup-graphify.ps1 -Refresh
#>
[CmdletBinding()]
param(
    [switch]$Status,
    [switch]$Refresh,
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'

# The version validated in Phase 2 (Claude outputs/CatholicConnect_Architecture_Assessment.md, section I).
# Change it only together with a re-run of the golden probes (Doc/Tooling/Graphify.md).
$PinnedVersion = '0.9.111'
$PythonVersion = '3.12'

function Write-Step([string]$Text) { Write-Host "[graphify] $Text" }
function Stop-Setup([string]$Text, [int]$Code = 1) { Write-Host "[graphify] ERROR: $Text" -ForegroundColor Red; exit $Code }

# --- repository ---------------------------------------------------------------------------------------------
$git = Get-Command git -ErrorAction SilentlyContinue
if (-not $git) { Stop-Setup 'git was not found on PATH. Install Git for Windows and run this script again.' }
$repoRoot = (& git -C $PSScriptRoot rev-parse --show-toplevel 2>$null)
if ($LASTEXITCODE -ne 0 -or -not $repoRoot) { Stop-Setup 'This script must live inside the CatholicConnect Git clone.' }
$repoRoot = $repoRoot.Trim()
if (-not (Test-Path (Join-Path $repoRoot '.graphifyignore'))) { Stop-Setup '.graphifyignore is missing in the repository root. Update your branch and run this script again.' }
Set-Location $repoRoot
$graphFile = Join-Path $repoRoot 'graphify-out\graph.json'

# --- tools ----------------------------------------------------------------------------------------------------
function Find-Tool([string]$Name, [string[]]$ExtraDirs) {
    $cmd = Get-Command $Name -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($dir in $ExtraDirs) {
        $candidate = Join-Path $dir "$Name.exe"
        if (Test-Path $candidate) { return $candidate }
    }
    return $null
}

$uvDirs = @(
    (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Links'),
    (Join-Path $env:USERPROFILE '.local\bin'),
    (Join-Path $env:USERPROFILE '.cargo\bin')
)
$uvPackages = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
if (Test-Path $uvPackages) {
    $uvDirs += (Get-ChildItem $uvPackages -Directory -Filter 'astral-sh.uv*' -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
}
$toolBin = Join-Path $env:USERPROFILE '.local\bin'
if (($env:Path -split ';') -notcontains $toolBin) { $env:Path = "$env:Path;$toolBin" }

function Get-InstalledGraphifyVersion {
    $exe = Find-Tool 'graphify' @($toolBin)
    if (-not $exe) { return $null }
    $first = (& $exe --version 2>$null | Select-Object -First 1)
    if ($first -match '(\d+\.\d+\.\d+)') { return $Matches[1] }
    return $null
}

$installed = Get-InstalledGraphifyVersion

# --- status ---------------------------------------------------------------------------------------------------
function Get-GraphCommit {
    # built_at_commit is the last key of graph.json: read the tail instead of parsing a 60 MB file.
    if (-not (Test-Path $graphFile)) { return $null }
    $stream = [System.IO.File]::OpenRead($graphFile)
    try {
        $take = [int][Math]::Min(4096, $stream.Length)
        $null = $stream.Seek(-$take, [System.IO.SeekOrigin]::End)
        $buffer = New-Object byte[] $take
        $null = $stream.Read($buffer, 0, $take)
    } finally { $stream.Dispose() }
    $tail = [System.Text.Encoding]::UTF8.GetString($buffer)
    if ($tail -match '"built_at_commit"\s*:\s*"([0-9a-fA-F]{7,40})"') { return $Matches[1] }
    return $null
}

function Show-Status {
    Write-Step "repository : $repoRoot"
    Write-Step ("graphify   : " + $(if ($installed) { "$installed (pinned $PinnedVersion)" } else { "not installed (pinned $PinnedVersion)" }))
    if (-not (Test-Path $graphFile)) { Write-Step 'graph      : missing (run this script without -Status to build it)'; return $false }
    $info = Get-Item $graphFile
    $commit = Get-GraphCommit
    Write-Step ("graph      : {0:N1} MB, built {1}" -f ($info.Length / 1MB), $info.LastWriteTime.ToString('yyyy-MM-dd HH:mm'))
    if (-not $commit) { Write-Step 'built from : unknown commit (rebuild with -Rebuild)'; return $false }
    $behind = (& git rev-list --count "$commit..HEAD" -- Source .graphifyignore 2>$null)
    if ($LASTEXITCODE -ne 0) { Write-Step "built from : $commit (not in this clone; rebuild with -Rebuild)"; return $false }
    $dirty = @(& git status --porcelain -- Source .graphifyignore).Count
    Write-Step "built from : $commit"
    Write-Step "behind     : $behind commit(s) touching Source or .graphifyignore; $dirty uncommitted file(s) there"
    return ([int]$behind -eq 0 -and $dirty -eq 0)
}

if ($Status) {
    $null = Show-Status
    exit 0
}

# --- install the pinned version -------------------------------------------------------------------------------
if ($installed -ne $PinnedVersion) {
    $uv = Find-Tool 'uv' $uvDirs
    if (-not $uv) {
        Stop-Setup "uv is not installed. Install it once with:  winget install --id astral-sh.uv -e   then open a new terminal and run this script again." 2
    }
    Write-Step "installing graphifyy $PinnedVersion (Python $PythonVersion, sql extra) with uv"
    & $uv tool install --python $PythonVersion --force "graphifyy[sql]==$PinnedVersion"
    if ($LASTEXITCODE -ne 0) { Stop-Setup 'uv could not install graphifyy. Check the network and run this script again.' }
    $installed = Get-InstalledGraphifyVersion
    if ($installed -ne $PinnedVersion) {
        Stop-Setup "graphify was installed but is not on PATH. Run:  uv tool update-shell   then open a new terminal and run this script again." 3
    }
}

# --- build or refresh -----------------------------------------------------------------------------------------
$current = $false
if ((Test-Path $graphFile) -and -not $Rebuild) { $current = Show-Status }
$needBuild = $Rebuild -or -not (Test-Path $graphFile) -or ($Refresh -and -not $current)

if (-not $needBuild) {
    if (Test-Path $graphFile) { Write-Step 'graph is ready (use -Refresh to update it when it is behind, -Rebuild to start over).' }
    exit 0
}

# Local, offline build: no model backend, no API key, no HTML. PYTHONHASHSEED keeps the result reproducible.
$env:GRAPHIFY_BACKEND = 'none'
$env:GRAPHIFY_VIZ_NODE_LIMIT = '0'
$env:PYTHONHASHSEED = '0'
foreach ($name in 'ANTHROPIC_API_KEY', 'OPENAI_API_KEY', 'GEMINI_API_KEY') { Remove-Item "Env:$name" -ErrorAction SilentlyContinue }

$graphifyExe = Find-Tool 'graphify' @($toolBin)
$arguments = @('extract', '.', '--code-only')
# Phase 2 measurement: "extract" and "update" re-read every file anyway (about 2 to 3 minutes), and an existing
# graph keeps the nodes of code that was deleted. So every build starts from a clean graphify-out/ (it holds only
# generated files).
$outDir = Join-Path $repoRoot 'graphify-out'
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
Write-Step ("building the graph: graphify {0} (2 to 3 minutes; nothing leaves this computer)" -f ($arguments -join ' '))
$watch = [System.Diagnostics.Stopwatch]::StartNew()
# Graphify prints hundreds of "extracted twice" notes on stderr; show only the summary and the warnings.
$ErrorActionPreference = 'Continue'
& $graphifyExe @arguments 2>&1 |
    ForEach-Object { "$_" } |
    Where-Object { $_ -match '^\[graphify extract\] (wrote|found|--code-only)|^\s+warning:' } |
    ForEach-Object { Write-Host ($_.Substring(0, [Math]::Min(220, $_.Length))) }
$ErrorActionPreference = 'Stop'
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $graphFile)) { Stop-Setup 'graphify did not produce graphify-out\graph.json. Run it again with:  graphify extract . --code-only' }
Write-Step ("done in {0:N0} s" -f $watch.Elapsed.TotalSeconds)
$null = Show-Status
Write-Step 'Nothing was committed. graphify-out/ is ignored by Git.'
