<#
.SYNOPSIS
    Offline drift check of the AI knowledge catalog: runs the extractor in dry-run mode for the Diocese and Parish portals and compares what it derives from the code with the committed snapshots in
    scripts/ai-knowledge/snapshots. No database is needed, so it can run in CI and before a commit. Exit code 0 = equal, 1 = any difference, 2 = the extractor or the check could not run.

.DESCRIPTION
    The AI chat answers from the PUBLISHED knowledge catalog. When a page, menu row, form field, action or endpoint of the Diocese or Parish portal changes, the catalog is stale until it is re-extracted,
    reviewed and published. This script detects the change in the code: every difference is printed as a NEW, REMOVED or CHANGED page (with what changed: route, title, fields, actions, endpoints,
    file rules, text), a NEW, REMOVED or CHANGED endpoint, or a changed glossary, followed by the exact next steps. The same procedure for a new portal and the full process are in
    Doc/Backend/AIKnowledgeExtractor.md ("Keeping the catalog current").

.PARAMETER Portal
    Diocese, Parish or All (default).
.PARAMETER Update
    Rewrites the committed snapshots with what the extractor derives now. Run it only after the Draft was extracted, reviewed and published (the snapshot says "the catalog was published from this code").
.PARAMETER SnapshotDir
    The folder of the committed snapshots (default: scripts/ai-knowledge/snapshots). The tests of this script point it at a temporary copy.
.PARAMETER RepoRoot
    The repository root (default: two levels above this script); passed to the extractor.

.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Test-AIKnowledgeDrift.ps1
.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Test-AIKnowledgeDrift.ps1 -Portal Parish -Update
#>
[CmdletBinding()]
param(
    [ValidateSet('Diocese', 'Parish', 'All')][string]$Portal = 'All',
    [switch]$Update,
    [string]$SnapshotDir,
    [string]$RepoRoot
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$root = if ($RepoRoot) { $RepoRoot } else { Split-Path -Parent (Split-Path -Parent $PSScriptRoot) }
$root = (Resolve-Path -LiteralPath $root).Path.TrimEnd('\')
$extractor = Join-Path $PSScriptRoot 'Build-AIKnowledge.ps1'
if (-not $SnapshotDir) { $SnapshotDir = Join-Path $PSScriptRoot 'snapshots' }
$portals = if ($Portal -eq 'All') { @('Diocese', 'Parish') } else { @($Portal) }
$utf8 = New-Object System.Text.UTF8Encoding($false)
$hostExe = (Get-Process -Id $PID).Path
$script:differences = 0

function Write-Difference([string]$Text) { $script:differences++; Write-Host "  $Text" -ForegroundColor Yellow }

# What changed on a page, in words: route, title, parent, the counts of fields, actions, endpoints and file rules, and the parts whose content changed with the same count.
function Get-PageChange($Old, $New) {
    $what = New-Object System.Collections.Generic.List[string]
    if ($Old.route -ne $New.route) { $what.Add("route '$($Old.route)' -> '$($New.route)'") }
    if ($Old.title -ne $New.title) { $what.Add("title '$($Old.title)' -> '$($New.title)'") }
    if ($Old.parent -ne $New.parent) { $what.Add("parent '$($Old.parent)' -> '$($New.parent)'") }
    foreach ($k in 'fields', 'actions', 'endpoints', 'files') {
        $o = [int]$Old.counts.$k; $n = [int]$New.counts.$k
        if ($o -ne $n) { $what.Add("$k $o -> $n") }
        elseif ($Old.parts.$k -ne $New.parts.$k) { $what.Add("$k changed ($n, same count, different content)") }
    }
    if ($Old.parts.meta -ne $New.parts.meta -and $Old.route -eq $New.route -and $Old.title -eq $New.title -and $Old.parent -eq $New.parent) { $what.Add('purpose text, sort order or menu link changed') }
    return $what
}

function Compare-Snapshot([string]$PortalName, $Old, $New) {
    $before = $script:differences
    foreach ($k in 'pages', 'modules', 'fields', 'actions', 'endpoints', 'fileRules', 'terms') {
        if ([int]$Old.totals.$k -ne [int]$New.totals.$k) { Write-Difference "TOTAL $k changed: $($Old.totals.$k) -> $($New.totals.$k)" }
    }
    $oldPages = @{}; foreach ($p in $Old.pages) { $oldPages[[string]$p.code] = $p }
    $newPages = @{}; foreach ($p in $New.pages) { $newPages[[string]$p.code] = $p }
    foreach ($p in $New.pages) {
        $label = if ([int]$p.kind -eq 1) { 'page' } else { 'module' }
        if (-not $oldPages.ContainsKey([string]$p.code)) { Write-Difference "NEW page ($label): $($p.code)  route '$($p.route)'  title '$($p.title)'  fields $($p.counts.fields), actions $($p.counts.actions), endpoints $($p.counts.endpoints)"; continue }
        $o = $oldPages[[string]$p.code]
        if ($o.hash -ne $p.hash) {
            $what = @(Get-PageChange $o $p)
            if ($what.Count -eq 0) { $what = @('content changed') }
            Write-Difference "CHANGED page ($label): $($p.code)  route '$($p.route)'  $($what -join '; ')"
        }
    }
    foreach ($p in $Old.pages) { if (-not $newPages.ContainsKey([string]$p.code)) { Write-Difference "REMOVED page: $($p.code)  route '$($p.route)'  title '$($p.title)'" } }
    $oldEp = @{}; foreach ($e in $Old.endpoints) { $oldEp[[string]$e.code] = [string]$e.hash }
    $newEp = @{}; foreach ($e in $New.endpoints) { $newEp[[string]$e.code] = [string]$e.hash }
    foreach ($c in ($newEp.Keys | Sort-Object)) {
        if (-not $oldEp.ContainsKey($c)) { Write-Difference "NEW endpoint: $c" }
        elseif ($oldEp[$c] -ne $newEp[$c]) { Write-Difference "CHANGED endpoint: $c  (verb, route or Swagger text)" }
    }
    foreach ($c in ($oldEp.Keys | Sort-Object)) { if (-not $newEp.ContainsKey($c)) { Write-Difference "REMOVED endpoint: $c" } }
    if ($Old.terms.hash -ne $New.terms.hash) { Write-Difference "CHANGED glossary: terms $($Old.terms.count) -> $($New.terms.count) (a message constant was added, removed or reworded)" }
    return ($script:differences - $before)
}

Write-Host "AI knowledge drift check ($($portals -join ', ')): the extractor reads the code, no database is used."
$tmpRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('ai-knowledge-drift-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tmpRoot | Out-Null
$failed = $false
try {
    foreach ($p in $portals) {
        $name = $p.ToLowerInvariant()
        $snapTmp = Join-Path $tmpRoot "snap-$name"; $outTmp = Join-Path $tmpRoot "out-$name"
        Write-Host "== $p"
        $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $log = (& $hostExe -NoProfile -File $extractor -Portal $p -DryRun -WriteSnapshot -SnapshotDir $snapTmp -OutDir $outTmp -RepoRoot $root 2>&1 | ForEach-Object { "$_" }) } finally { $ErrorActionPreference = $previous }
        $fresh = Join-Path $snapTmp "$name.json"
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $fresh)) {
            Write-Host "  The extractor failed for $p (exit $LASTEXITCODE). Its output:" -ForegroundColor Red
            $log | Select-Object -Last 15 | ForEach-Object { Write-Host "    $_" }
            $failed = $true; continue
        }
        $committed = Join-Path $SnapshotDir "$name.json"
        if ($Update) {
            New-Item -ItemType Directory -Force -Path $SnapshotDir | Out-Null
            $newBytes = [System.IO.File]::ReadAllBytes($fresh)
            if ((Test-Path -LiteralPath $committed) -and ([System.Linq.Enumerable]::SequenceEqual([byte[]][System.IO.File]::ReadAllBytes($committed), [byte[]]$newBytes))) { Write-Host "  Snapshot $name.json is already current." }
            else { [System.IO.File]::WriteAllBytes($committed, $newBytes); Write-Host "  Snapshot $name.json written." }
            continue
        }
        if (-not (Test-Path -LiteralPath $committed)) { Write-Difference "No committed snapshot for $p ($committed): run this script with -Portal $p -Update once the catalog is published."; continue }
        $old = [System.IO.File]::ReadAllText($committed, $utf8) | ConvertFrom-Json
        $new = [System.IO.File]::ReadAllText($fresh, $utf8) | ConvertFrom-Json
        $count = Compare-Snapshot $p $old $new
        if ($count -eq 0) { Write-Host "  $p is equal to the committed snapshot ($($new.totals.pages) pages, $($new.totals.endpoints) endpoints)." -ForegroundColor Green }
        else {
            Write-Host ''
            Write-Host "  The $p portal changed in code since the catalog snapshot ($count difference(s)). The chat answers from the Published catalog, so it is stale until you:" -ForegroundColor Red
            Write-Host "    1. powershell -NoProfile -File scripts\ai-knowledge\Build-AIKnowledge.ps1 -Portal $p -Load -Server <server> -Database <scratch database>   (load into a fresh Draft; the extractor never publishes)"
            Write-Host "    2. Review the Draft on the AI Knowledge page of the Acutis portal (/ai-knowledge): the diff lists the same pages; fix the texts the code cannot give, then publish it."
            Write-Host "    3. Answer the FAQ entries flagged Needs Review (AI FAQ page) and check the Knowledge Freshness strip is green."
            Write-Host "    4. powershell -NoProfile -File scripts\ai-knowledge\Test-AIKnowledgeDrift.ps1 -Portal $p -Update   (rewrites the snapshot; commit it with the change)"
        }
    }
} finally {
    Remove-Item -LiteralPath $tmpRoot -Recurse -Force -ErrorAction SilentlyContinue
}
if ($failed) { exit 2 }
if ($Update) { exit 0 }
if ($script:differences -gt 0) { Write-Host ''; Write-Host "Drift: $($script:differences) difference(s)." -ForegroundColor Red; exit 1 }
Write-Host ''
Write-Host 'No drift: the code still matches the snapshots of the published catalog.' -ForegroundColor Green
exit 0
