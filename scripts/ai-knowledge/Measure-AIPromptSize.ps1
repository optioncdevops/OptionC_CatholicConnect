<#
.SYNOPSIS
    OFFLINE estimate of the system prompt of the AI portal chat, per page: is the stable prefix large enough for prompt caching to be used at all? No key, no network, no database.

.DESCRIPTION
    The chat builds its system prompt in blocks: (1) the fixed instructions (AIChatPrompt.Body, plus the concise-answer line when AIChat:ConciseAnswers is on), (2) the rules pack with its legend,
    (3) the page pack of the page the user is on, (4) the account's name, language and tone. Blocks 1 to 3 are the stable start that may be cached; AIPromptSizeEstimator.PlanCache asks the provider to
    cache a block only when the estimated tokens of everything up to and including it reach AIChat:CacheMinPrefixTokens (default 1024). Below that the prompt is sent uncached. This script rebuilds
    the three stable blocks without a provider and answers: for how many pages is the stable prefix below the minimum?

    Where every number comes from (nothing is typed in by hand, so nothing goes stale silently):
      - Instruction text, the concise-answer line, the rules and page lead lines and the characters-per-token constant are READ FROM THE C# SOURCE (AIChatPrompt.cs, AIPromptSizeEstimator.cs) by a
        simple extraction: a `public const string Name = "..." + "...";` declaration is read literal by literal, `\"` `\\` `\n` unescaped. If a constant is renamed or no longer a plain
        string constant the script stops with exit 1 and says which one, instead of printing a wrong number; Test-MeasureAITokens.ps1 also checks that the extracted text is sane.
      - The rules pack and its legend are READ FROM Source/Database/AIAssistant/008_AIAssistant_Guardrail.sql (the seeded LOCKED rules) and 018_AIAssistant_Guardrail_Manage.sql (the legend; rendered like usp_Guardrail_Manage ActionId 7). Staff rules added
        in the Acutis portal are not known offline and make the real pack larger. If the seed cannot be read the rules size is skipped with a note (and counted as 0).
      - The page packs come from the extractor: Build-AIKnowledge.ps1 -DryRun -PackReport renders every menu page pack in PowerShell exactly like usp_Knowledge_RenderPacks (the largest Parish pack it
        gives, 1077 tokens, equals the largest pack the extractor test reads back from a scratch database). Staff edits on the AI Knowledge page change a pack and are not known offline.
      - The drift snapshot scripts/ai-knowledge/snapshots/{portal}.json is only used to check that the page count of the extractor equals the committed one (otherwise run Test-AIKnowledgeDrift.ps1).
    The estimate is characters divided by AIPromptSizeEstimator.CharsPerToken (4), rounded up, per block, exactly like the service; the provider counts real tokens and may count more or fewer.

.PARAMETER Portal
    Diocese, Parish or Both (default).
.PARAMETER CacheMinPrefixTokens
    The minimum estimated prefix for caching (default 1024, the AIChat:CacheMinPrefixTokens default).
.PARAMETER ConciseWordLimit
    The number in the concise-answer line (default 120, AIChat:ConciseWordLimit).
.PARAMETER NoConcise
    Leave the concise-answer line out (AIChat:ConciseAnswers = false).
.PARAMETER Top
    How many of the largest and of the smallest pages are listed (default 10).
.PARAMETER RepoRoot
    The repository root (default: two levels above this script).

.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Measure-AIPromptSize.ps1
.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Measure-AIPromptSize.ps1 -Portal Parish -CacheMinPrefixTokens 2048

    Exit code: 0 success, 1 a source could not be read, 2 bad parameters.
#>
[CmdletBinding()]
param(
    [string]$Portal = 'Both',
    [string]$CacheMinPrefixTokens = '1024',
    [string]$ConciseWordLimit = '120',
    [switch]$NoConcise,
    [string]$Top = '10',
    [string]$RepoRoot
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

function Stop-WithUsage([string]$Message) { [Console]::Error.WriteLine("Bad parameters: $Message"); exit 2 }
function Stop-WithFailure([string]$Message) { [Console]::Error.WriteLine("Cannot estimate: $Message"); exit 1 }
function ConvertTo-BoundedInt([string]$Text, [string]$Name, [int]$Min, [int]$Max) {
    $n = 0
    if (-not [int]::TryParse($Text, [ref]$n) -or $n -lt $Min -or $n -gt $Max) { Stop-WithUsage "$Name must be a whole number from $Min to $Max (got '$Text')." }
    return $n
}

if ($Portal -notin @('Diocese', 'Parish', 'Both')) { Stop-WithUsage "-Portal must be Diocese, Parish or Both (got '$Portal')." }
$minPrefix = ConvertTo-BoundedInt $CacheMinPrefixTokens '-CacheMinPrefixTokens' 1 1000000
$wordLimit = ConvertTo-BoundedInt $ConciseWordLimit '-ConciseWordLimit' 20 2000
$topCount = ConvertTo-BoundedInt $Top '-Top' 1 100
$root = if ($RepoRoot) { $RepoRoot } else { Split-Path -Parent (Split-Path -Parent $PSScriptRoot) }
if (-not (Test-Path -LiteralPath $root)) { Stop-WithUsage "repository root not found: $root" }
$root = (Resolve-Path -LiteralPath $root).Path.TrimEnd('\')

# ---- reading the C# constants ---------------------------------------------------------------------------------------------------------------------------------------------------
$appDir = Join-Path $root 'Source\Backend\src\Services\AIAssistant\CatholicConnect.AIAssistant.Application'
$promptFile = Join-Path $appDir 'Constants\AIChatPrompt.cs'
$estimatorFile = Join-Path $appDir 'Services\AIChat\AIPromptSizeEstimator.cs'
foreach ($f in @($promptFile, $estimatorFile)) { if (-not (Test-Path -LiteralPath $f)) { Stop-WithFailure "source file not found: $f" } }
$promptText = [System.IO.File]::ReadAllText($promptFile, [System.Text.Encoding]::UTF8)
$estimatorText = [System.IO.File]::ReadAllText($estimatorFile, [System.Text.Encoding]::UTF8)

# The value of `public const string Name = "a" + "b";`: the string literals up to the semicolon, unescaped.
function Get-StringConstant([string]$Source, [string]$Name) {
    $head = [regex]::Match($Source, 'public\s+const\s+string\s+' + [regex]::Escape($Name) + '\s*=\s*')
    if (-not $head.Success) { Stop-WithFailure "the string constant '$Name' was not found in AIChatPrompt.cs (renamed or removed: update scripts/ai-knowledge/Measure-AIPromptSize.ps1)." }
    $literal = New-Object System.Text.RegularExpressions.Regex('\G\s*(?:\+\s*)?"((?:[^"\\]|\\.)*)"')
    $pos = $head.Index + $head.Length
    $sb = New-Object System.Text.StringBuilder
    $count = 0
    while ($true) {
        $m = $literal.Match($Source, $pos)
        if (-not $m.Success) { break }
        [void]$sb.Append($m.Groups[1].Value)
        $pos = $m.Index + $m.Length
        $count++
    }
    if ($count -eq 0 -or $Source.Substring($pos).TrimStart()[0] -ne ';') { Stop-WithFailure "the constant '$Name' is not a plain string literal (or a concatenation of them) in AIChatPrompt.cs: update the extraction." }
    return ($sb.ToString().Replace('\n', "`n").Replace('\t', "`t").Replace('\"', '"').Replace('\\', '\'))
}

$cpt = [regex]::Match($estimatorText, 'public\s+const\s+int\s+CharsPerToken\s*=\s*(\d+)\s*;')
if (-not $cpt.Success) { Stop-WithFailure 'CharsPerToken was not found in AIPromptSizeEstimator.cs.' }
$charsPerToken = [int]$cpt.Groups[1].Value
$stable = [regex]::Match($promptText, 'public\s+const\s+int\s+StableBlockCount\s*=\s*(\d+)\s*;')
if (-not $stable.Success -or [int]$stable.Groups[1].Value -ne 3) { Stop-WithFailure 'AIChatPrompt.StableBlockCount is not 3 any more: the block layout this script models (instructions, rules, page) changed; update it.' }

$body = Get-StringConstant $promptText 'Body'
$conciseLead = Get-StringConstant $promptText 'ConciseLead'
$conciseTail = Get-StringConstant $promptText 'ConciseTail'
$rulesLead = Get-StringConstant $promptText 'RulesLead'
$pageLead = Get-StringConstant $promptText 'PageLead'
$instructions = if ($NoConcise) { $body } else { "$body $conciseLead$wordLimit$conciseTail" }

function Get-Tokens([string]$Text) { if ([string]::IsNullOrEmpty($Text)) { return 0 }; return [int][math]::Floor(($Text.Length + $charsPerToken - 1) / $charsPerToken) }

# ---- the rules pack (seed of script 008, the legend of script 018) ----------------------------------------------------------------------------------------------------------------------------------------
$rulesNote = $null
$rulesBlock = ''
$ruleCount = 0
$guardrailFile = Join-Path $root 'Source\Database\AIAssistant\008_AIAssistant_Guardrail.sql'
$guardrailProcFile = Join-Path $root 'Source\Database\AIAssistant\018_AIAssistant_Guardrail_Manage.sql'
if (-not ((Test-Path -LiteralPath $guardrailFile) -and (Test-Path -LiteralPath $guardrailProcFile))) { $rulesNote = 'script 008 or 018 not found: the rules block is skipped (counted as 0).' }
else {
    $sql = [System.IO.File]::ReadAllText($guardrailFile, [System.Text.Encoding]::UTF8)
    $legendSql = [System.IO.File]::ReadAllText($guardrailProcFile, [System.Text.Encoding]::UTF8)
    $legendMatch = [regex]::Match($legendSql, "CAST\(N'(Format: [^']*)'\s*\+\s*N'([^']*)'\s*\+\s*N'(L\|[^']*)'\s+AS nvarchar")
    $valuesStart = $sql.IndexOf('USING (VALUES', [System.StringComparison]::Ordinal)
    $valuesEnd = if ($valuesStart -ge 0) { $sql.IndexOf(') AS source', $valuesStart, [System.StringComparison]::Ordinal) } else { -1 }
    if (-not $legendMatch.Success -or $valuesStart -lt 0 -or $valuesEnd -lt 0) { $rulesNote = 'the seed of script 008 or the legend of script 018 could not be read: the rules block is skipped (counted as 0).' }
    else {
        $legend = $legendMatch.Groups[1].Value + $legendMatch.Groups[2].Value + $legendMatch.Groups[3].Value
        $seed = $sql.Substring($valuesStart, $valuesEnd - $valuesStart)
        $rowPattern = "\(\s*'([A-Z_]+)'\s*,\s*'[A-Za-z]+'\s*,\s*'([A-Za-z]+)'\s*,\s*'([A-Za-z]+)'\s*,\s*([01])\s*,\s*([01])\s*,\s*(NULL|\d)\s*,\s*N'((?:[^']|'')*)'"
        $lines = New-Object System.Collections.Generic.List[string]
        foreach ($m in ([regex]::Matches($seed, $rowPattern) | Sort-Object { $_.Groups[1].Value })) {
            $effect = if ($m.Groups[2].Value -eq 'RequireConfirmation') { 'confirm' } else { $m.Groups[2].Value.ToLowerInvariant() }
            $when = New-Object System.Collections.Generic.List[string]
            if ($m.Groups[4].Value -eq '1') { $when.Add('change') }
            if ($m.Groups[5].Value -eq '1') { $when.Add('destructive') }
            if ($m.Groups[6].Value -ne 'NULL') { $when.Add('sens>=' + $m.Groups[6].Value) }
            $lines.Add('R|L|' + $m.Groups[1].Value + '|' + $effect + '|' + $m.Groups[3].Value.ToLowerInvariant() + '|' + $(if ($when.Count -gt 0) { $when -join ',' } else { '-' }) + '|' + $m.Groups[7].Value.Replace("''", "'"))
        }
        $ruleCount = $lines.Count
        if ($ruleCount -eq 0) { $rulesNote = 'no seeded rule could be read from script 008: the rules block is skipped (counted as 0).' }
        else { $rulesBlock = $rulesLead + $legend + "`n" + ($lines -join "`n") }
    }
}

$instructionTokens = Get-Tokens $instructions
$rulesTokens = Get-Tokens $rulesBlock
$fixedPrefix = $instructionTokens + $rulesTokens
$pageLeadTokens = Get-Tokens $pageLead

# ---- the page packs from the extractor ------------------------------------------------------------------------------------------------------------------------------------------
$extractor = Join-Path $PSScriptRoot 'Build-AIKnowledge.ps1'
if (-not (Test-Path -LiteralPath $extractor)) { Stop-WithFailure "extractor not found: $extractor" }
$powershellExe = (Get-Process -Id $PID).Path

function Get-Percentile([int[]]$Sorted, [double]$P) {
    if ($Sorted.Count -eq 0) { return 0 }
    $i = [int][math]::Ceiling($P * $Sorted.Count) - 1
    return $Sorted[[math]::Max(0, [math]::Min($i, $Sorted.Count - 1))]
}

function Get-PortalPacks([string]$P) {
    $out = Join-Path ([System.IO.Path]::GetTempPath()) ('ai-prompt-size-' + $P.ToLowerInvariant() + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
    try {
        $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $lines = @(& $powershellExe -NoProfile -File $extractor -Portal $P -DryRun -PackReport -OutDir $out -RepoRoot $root 2>&1 | ForEach-Object { "$_" }) } finally { $ErrorActionPreference = $previous }
    }
    finally { if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force -ErrorAction SilentlyContinue } }
    $packs = New-Object System.Collections.Generic.List[object]
    foreach ($l in $lines) {
        if ($l -match '^PACK\|(.*)\|(\d+)\|(\d+)$') { $packs.Add([pscustomobject]@{ Route = $Matches[1]; Chars = [int]$Matches[2]; Tokens = [int]$Matches[3] }) }
    }
    if ($packs.Count -eq 0) { Stop-WithFailure ("the extractor gave no pack report for $P. Its last output lines: " + (($lines | Select-Object -Last 3) -join ' / ')) }
    return , $packs.ToArray()
}

$portals = if ($Portal -eq 'Both') { @('Diocese', 'Parish') } else { @($Portal) }
Write-Host ('AI prompt size estimate (offline: no key, no network, no database). Estimate = characters / {0}, rounded up, per block.' -f $charsPerToken)
Write-Host ('Cache minimum prefix: {0} estimated tokens. Concise-answer line: {1}.' -f $minPrefix, $(if ($NoConcise) { 'off' } else { "on ($wordLimit words)" }))
Write-Host ''
Write-Host 'Fixed blocks (the same for every page and every account)'
Write-Host ('  instructions (block 1) : {0,5} tokens  ({1} chars; AIChatPrompt.Body{2})' -f $instructionTokens, $instructions.Length, $(if ($NoConcise) { '' } else { ' + concise line' }))
if ($rulesNote) { Write-Host ('  rules pack   (block 2) : skipped - {0}' -f $rulesNote) }
else { Write-Host ('  rules pack   (block 2) : {0,5} tokens  ({1} chars; the {2} seeded locked rules with the legend; staff rules would add to it)' -f $rulesTokens, $rulesBlock.Length, $ruleCount) }
Write-Host ('  fixed prefix (1 + 2)   : {0,5} tokens  -> {1}' -f $fixedPrefix, $(if ($fixedPrefix -ge $minPrefix) { 'ALONE reaches the minimum: the rules prefix is cached for every page' } else { "{0} tokens short of the minimum on its own: a page needs a block of at least {1} tokens" -f ($minPrefix - $fixedPrefix), ($minPrefix - $fixedPrefix) }))
Write-Host ('  page block lead        : {0,5} tokens  (the text before each page pack)' -f $pageLeadTokens)

$summaryRows = New-Object System.Collections.Generic.List[object]
foreach ($p in $portals) {
    $packs = Get-PortalPacks $p
    $pages = @($packs | ForEach-Object {
            $pagePrefix = $instructionTokens + $rulesTokens + $pageLeadTokens + [int]$_.Tokens
            [pscustomobject]@{ Route = $_.Route; PackTokens = [int]$_.Tokens; Prefix = $pagePrefix; Eligible = ($pagePrefix -ge $minPrefix) }
        })
    $packSorted = @($pages | ForEach-Object { $_.PackTokens } | Sort-Object)
    $prefixSorted = @($pages | ForEach-Object { $_.Prefix } | Sort-Object)
    $below = @($pages | Where-Object { -not $_.Eligible })
    $snapshotFile = Join-Path $PSScriptRoot ('snapshots\' + $p.ToLowerInvariant() + '.json')
    $snapshotNote = 'no committed snapshot to compare'
    if (Test-Path -LiteralPath $snapshotFile) {
        $snap = [System.IO.File]::ReadAllText($snapshotFile, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
        $snapPages = [int]$snap.totals.pages
        $snapshotNote = if ($snapPages -eq $pages.Count) { "page count equals the committed snapshot ($snapPages)" } else { "DRIFT: the extractor reads $($pages.Count) pages, the committed snapshot has $snapPages (run Test-AIKnowledgeDrift.ps1)" }
    }
    Write-Host ''
    Write-Host ('==== {0} portal ====' -f $p)
    Write-Host ('  pages with a route     : {0}   ({1})' -f $pages.Count, $snapshotNote)
    Write-Host ('  page pack tokens       : min {0}, median {1}, p90 {2}, max {3}' -f (Get-Percentile $packSorted 0), (Get-Percentile $packSorted 0.5), (Get-Percentile $packSorted 0.9), (Get-Percentile $packSorted 1))
    Write-Host ('  stable prefix tokens   : min {0}, median {1}, p90 {2}, max {3}   (instructions + rules + page block)' -f (Get-Percentile $prefixSorted 0), (Get-Percentile $prefixSorted 0.5), (Get-Percentile $prefixSorted 0.9), (Get-Percentile $prefixSorted 1))
    Write-Host ('  BELOW the minimum ({0}) : {1} of {2} pages = {3} %   -> prompt caching is skipped on these pages' -f $minPrefix, $below.Count, $pages.Count, [math]::Round(100.0 * $below.Count / $pages.Count, 1))
    Write-Host ('  cache-eligible pages   : {0} of {1} = {2} %' -f ($pages.Count - $below.Count), $pages.Count, [math]::Round(100.0 * ($pages.Count - $below.Count) / $pages.Count, 1))
    $sweep = foreach ($t in @(512, 768, 1024, 1536, 2048)) { $n = @($pages | Where-Object { $_.Prefix -lt $t }).Count; '{0}: {1} below' -f $t, $n }
    Write-Host ('  below other minimums   : ' + ($sweep -join ';  '))
    Write-Host ('  {0} largest pages (route, pack tokens, stable prefix, eligible):' -f $topCount)
    foreach ($z in ($pages | Sort-Object @{ Expression = 'PackTokens'; Descending = $true }, Route | Select-Object -First $topCount)) { Write-Host ('      {0,-30} {1,5} {2,6}   {3}' -f $z.Route, $z.PackTokens, $z.Prefix, $(if ($z.Eligible) { 'yes' } else { 'no' })) }
    Write-Host ('  {0} smallest pages:' -f $topCount)
    foreach ($z in ($pages | Sort-Object PackTokens, Route | Select-Object -First $topCount)) { Write-Host ('      {0,-30} {1,5} {2,6}   {3}' -f $z.Route, $z.PackTokens, $z.Prefix, $(if ($z.Eligible) { 'yes' } else { 'no' })) }
    $summaryRows.Add([pscustomobject]@{ Portal = $p; Pages = $pages.Count; Below = $below.Count })
}

Write-Host ''
Write-Host 'Summary'
foreach ($s in $summaryRows) { Write-Host ('  {0,-8} {1} of {2} pages ({3} %) are below the cache minimum of {4} tokens' -f $s.Portal, $s.Below, $s.Pages, [math]::Round(100.0 * $s.Below / $s.Pages, 1), $minPrefix) }
Write-Host '  Notes: the estimate is chars / 4 like the service; the provider counts real tokens and has its own minimum per model. Staff rules and edits of a pack on the AI Knowledge page change the real sizes.'
Write-Host '  A page below the minimum is simply sent uncached (no cost, no saving): lowering CacheMinPrefixTokens below the provider minimum would only cost a cache write that is never read.'
exit 0
