<#
.SYNOPSIS
    Knowledge extractor of the AI Integration module: builds the knowledge catalog JSON of one portal (Diocese or Parish) from the source code and, on request, loads it into a
    DRAFT version of a SCRATCH database through AIAssistant.usp_Knowledge_Manage. It never publishes (publishing is a staff decision in the Acutis UI).

.DESCRIPTION
    Every source is read only; nothing is executed against a live API and no appsettings file is read. Only what a source states is written: a text a source does not give is left
    empty. Spanish texts are not produced (staff add them later), so the Spanish columns the tables require carry an empty string.

    Sources (the summary the script prints lists what each one contributed):
      1 Menu       Source/Database/2.Script: the seed MERGE / INSERT / UPDATE / DELETE statements of {Portal}.ModuleFeature are replayed in script order (text only, nothing is run),
                   or -MenuDatabase: a read-only SELECT on {Portal}.ModuleFeature of a live database (use it to check the replay).
      2 Frontend   Source/Frontend/{diocese|parish}/src/modules: the page files of the module that names the menu route, their form controls with a literal label (field label, type,
                   required, maximum length from the *_FIELD_LIMITS constants) and their tab labels.
      3 Backend    Source/Backend/src/Services/{Portal}/*.API: every controller action (HTTP verb, route, ActionName constant, the [FeatureAccess] feature that ties a controller to a
                   menu page, the Swagger summary and description). The Application project's {Portal}Feature enum gives the feature ids.
      4 Messages   the {Portal}Messages constants of the Application project's message catalogs become glossary terms (English only; the XML summary is the meaning).
      5 Files      the *FILE_LIMITS constants of the frontend validators of a page's module become its file rules.
    The architecture catalogue .claude/architecture/{Portal}/pages.md is used as a cross-check only (what it names that the extraction did not find).

.PARAMETER Portal
    Diocese or Parish.
.PARAMETER DryRun
    Default. Writes the JSON files to -OutDir and prints counts per page, field, action and endpoint, and the list of gaps.
.PARAMETER Load
    Also creates (or reuses) the open Draft of the portal on -Server / -Database (ActionId 1), upserts pages, endpoints and terms with ReplaceAll (2, 4, 5), renders the packs (6) and
    prints the diff against the Published version (7). Never publishes.
.PARAMETER Server
    SQL Server instance of the target database (Windows authentication only; there is no password parameter and no default: the shared dev server is never assumed).
.PARAMETER Database
    Target database. A name that does not end in _scratch is refused unless -AllowNonScratch is passed.
.PARAMETER SqlUser
    A SQL login for -Load (and a -MenuDatabase read) instead of the Windows sign-in; its password is read only from the environment variable SQLCMDPASSWORD.
.PARAMETER AllowNonScratch
    Explicit permission to load into a database whose name does not end in _scratch.
.PARAMETER OutDir
    Where the JSON files are written. Must be outside the repository (default: the temp folder, ai-knowledge-{portal}).
.PARAMETER MenuServer
.PARAMETER MenuDatabase
    Optional: read the menu from {Portal}.ModuleFeature of this database (read only SELECT, Windows authentication) instead of replaying the scripts.
.PARAMETER BuildLabel
    Free text stored on the Draft (default: the git commit of the repository, when git answers).
.PARAMETER WriteSnapshot
    Also writes the DRIFT SNAPSHOT {portal}.json: per page its code, route, title, parent, counts and a content hash of everything the extractor derives for it (fields, actions, endpoints, file rules),
    the endpoints and the glossary as hashes, and the totals. Stable order, no timestamp, no machine path, no secret: two runs on the same code give the same bytes. The committed snapshots are in
    scripts/ai-knowledge/snapshots and are compared by Test-AIKnowledgeDrift.ps1 (no database needed).
.PARAMETER SnapshotDir
    Where -WriteSnapshot writes (default: scripts/ai-knowledge/snapshots of the repository).
.PARAMETER PackReport
    Also renders, in PowerShell and without a database, the page pack of every menu page exactly as AIAssistant.usp_Knowledge_RenderPacks lays it out (P, F, A, X, L lines) and prints one line per
    page 'PACK|route|characters|estimated tokens' (characters / 4, rounded up, the PackTokenEstimate rule) with the min, median, p90 and max. Read only; used by scripts/ai-knowledge/Measure-AIPromptSize.ps1.

.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Build-AIKnowledge.ps1 -Portal Diocese -DryRun
.EXAMPLE
    powershell -NoProfile -File scripts\ai-knowledge\Build-AIKnowledge.ps1 -Portal Parish -Load -Server .\SQLEXPRESS -Database aiassistant_scratch
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][ValidateSet('Diocese', 'Parish')][string]$Portal,
    [switch]$DryRun,
    [switch]$Load,
    [string]$Server,
    [string]$Database,
    [string]$SqlUser,
    [switch]$AllowNonScratch,
    [string]$OutDir,
    [string]$MenuServer,
    [string]$MenuDatabase,
    [string]$BuildLabel,
    [string]$RepoRoot,
    [switch]$WriteSnapshot,
    [string]$SnapshotDir,
    [switch]$PackReport
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

# ==== common helpers ============================================================================================================================================================

function Read-Text([string]$Path) { return [System.IO.File]::ReadAllText($Path, [System.Text.Encoding]::UTF8) }

# Removes -- and /* */ comments of T-SQL without touching quoted text.
function Remove-SqlComment([string]$Text) {
    $sb = New-Object System.Text.StringBuilder
    $i = 0; $n = $Text.Length
    while ($i -lt $n) {
        $c = $Text[$i]
        if ($c -eq "'") {
            [void]$sb.Append($c); $i++
            while ($i -lt $n) {
                [void]$sb.Append($Text[$i])
                if ($Text[$i] -eq "'") { if ($i + 1 -lt $n -and $Text[$i + 1] -eq "'") { $i++; [void]$sb.Append("'") } else { $i++; break } }
                $i++
            }
            continue
        }
        if ($c -eq '-' -and $i + 1 -lt $n -and $Text[$i + 1] -eq '-') { while ($i -lt $n -and $Text[$i] -ne "`n") { $i++ }; continue }
        if ($c -eq '/' -and $i + 1 -lt $n -and $Text[$i + 1] -eq '*') {
            $i += 2
            while ($i + 1 -lt $n -and -not ($Text[$i] -eq '*' -and $Text[$i + 1] -eq '/')) { $i++ }
            $i += 2; continue
        }
        [void]$sb.Append($c); $i++
    }
    return $sb.ToString()
}

function Convert-SqlLiteral([string]$Literal) {
    $t = $Literal.Trim()
    if ($t -eq 'NULL') { return $null }
    if ($t -match "^N'(.*)'$" -and $t.Length -ge 3) { return $Matches[1].Replace("''", "'") }
    if ($t -match '^-?\d+$') { return [int]$t }
    return $null
}

# Kebab slug of a text, used for stable page codes.
function ConvertTo-Slug([string]$Text) {
    $s = ($Text.ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
    if ($s -eq '') { return 'x' }
    return $s
}

# Plain text safe for the pack: single line, no pipe (the procedure replaces them too; doing it here keeps the JSON equal to what is stored).
function Format-PackText([string]$Text, [int]$Max) {
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    $t = ($Text -replace '[\r\n\t]+', ' ' -replace '\s{2,}', ' ' -replace '\|', '/').Trim()
    if ($t.Length -gt $Max) { $t = $t.Substring(0, $Max - 3).TrimEnd() + '...' }
    return $t
}

# ==== source 1: the menu ====================================================================================================================================================

# Replays the statements that write {Portal}.ModuleFeature in the numbered scripts, in script order. Text work only: nothing is executed. Returns the rows (Id, ParentId, Title,
# Kind, RoutePath, Icon, SortOrder, IsActive) and the statements it could not read.
function Get-MenuFromScripts([string]$Root, [string]$P) {
    $rows = @{}
    $warnings = New-Object System.Collections.Generic.List[string]
    $dir = Join-Path $Root 'Source\Database\2.Script'
    $files = @(Get-ChildItem -LiteralPath $dir -Filter '*.sql' | Sort-Object Name)
    $lit = "(?:NULL|-?\d+|N'(?:[^']|'')*')"
    $tuple = [regex]("\(\s*(\d+)\s*,\s*(NULL|\d+)\s*,\s*N'((?:[^']|'')*)'\s*,\s*(\d)\s*,\s*(NULL|N'(?:[^']|'')*')\s*,\s*(NULL|N'(?:[^']|'')*')\s*(?:,\s*(\d+)\s*)?(?:,\s*([01])\s*)?\)")
    $tuple5 = [regex]("\(\s*(\d+)\s*,\s*N'((?:[^']|'')*)'\s*,\s*(\d)\s*,\s*(NULL|N'(?:[^']|'')*')\s*,\s*(NULL|N'(?:[^']|'')*')\s*\)")
    foreach ($file in $files) {
        $raw = Read-Text $file.FullName
        if ($raw -notmatch "$P\.ModuleFeature") { continue }
        $clean = Remove-SqlComment $raw
        foreach ($batch in [regex]::Split($clean, '(?im)^\s*GO\s*$')) {
            if ($batch -notmatch "(?i)\b$P\.ModuleFeature\b") { continue }
            # a script may write both portals in one batch: the statements of the other portal are left out
            $other = if ($P -eq 'Diocese') { 'Parish' } else { 'Diocese' }
            $batch = (@([regex]::Split($batch, ';') | Where-Object { $_ -notmatch "(?i)\b$other\.ModuleFeature\b" }) -join ";`n")
            # (a) rows: MERGE / INSERT value lists of the 6, 7 or 8 column shape, and the 5 column shape of the single-row merges
            if ($batch -match "(?i)(MERGE|INSERT\s+INTO)\s+$P\.ModuleFeature") {
                $replace = $batch -match '(?i)WHEN\s+MATCHED'
                $sortVar = $null
                if ($batch -match "(?i)DECLARE\s+@SortOrder\s+int\s*=\s*ISNULL\(\(SELECT\s+SortOrder\s+FROM\s+$P\.ModuleFeature\s+WHERE\s+Id\s*=\s*(\d+)\)\s*,\s*(\d+)\)") {
                    $refId = [int]$Matches[1]; $sortVar = if ($rows.ContainsKey($refId)) { [int]$rows[$refId].SortOrder } else { [int]$Matches[2] }
                }
                $found = 0
                foreach ($m in $tuple.Matches($batch)) {
                    $g = $m.Groups
                    $row = [ordered]@{
                        Id = [int]$g[1].Value; ParentId = $(if ($g[2].Value -eq 'NULL') { $null } else { [int]$g[2].Value }); Title = (Convert-SqlLiteral ("N'" + $g[3].Value + "'"))
                        Kind = [int]$g[4].Value; RoutePath = (Convert-SqlLiteral $g[5].Value); Icon = (Convert-SqlLiteral $g[6].Value)
                        SortOrder = $(if ($g[7].Success) { [int]$g[7].Value } elseif ($null -ne $sortVar) { $sortVar } else { 0 })
                        IsActive = $(if ($g[8].Success) { [int]$g[8].Value } else { 1 })
                    }
                    if ($rows.ContainsKey($row.Id) -and -not $replace) { continue }
                    $rows[$row.Id] = $row; $found++
                }
                if ($found -eq 0 -and $batch -match '(?i)USING\s*\(VALUES') {
                    foreach ($m in $tuple5.Matches($batch)) {
                        $g = $m.Groups; $id = [int]$g[1].Value
                        $row = [ordered]@{ Id = $id; ParentId = $null; Title = (Convert-SqlLiteral ("N'" + $g[2].Value + "'")); Kind = [int]$g[3].Value; RoutePath = (Convert-SqlLiteral $g[4].Value)
                                           Icon = (Convert-SqlLiteral $g[5].Value); SortOrder = $(if ($null -ne $sortVar) { $sortVar } else { 0 }); IsActive = 1 }
                        if ($rows.ContainsKey($id) -and -not $replace) { continue }
                        $rows[$id] = $row; $found++
                    }
                }
                if ($found -eq 0) { $warnings.Add("$($file.Name): a write of $P.ModuleFeature with no readable rows") }
            }
            # (b) UPDATE {Portal}.ModuleFeature SET col = literal, ... WHERE Id = n | Id IN (..)
            foreach ($m in [regex]::Matches($batch, "(?is)\bUPDATE\s+$P\.ModuleFeature\s+SET\s+((?:'[^']*'|[^;'])+?)\s+WHERE\s+Id\s*(?:=\s*(\d+)|IN\s*\(([\d,\s]+)\))")) {
                $ids = if ($m.Groups[2].Success) { @([int]$m.Groups[2].Value) } else { @($m.Groups[3].Value -split ',' | ForEach-Object { [int]$_.Trim() }) }
                $assign = [regex]::Matches($m.Groups[1].Value, "(?i)(\w+)\s*=\s*($lit)(?=\s*(?:,|$))")
                if ($assign.Count -eq 0) { $warnings.Add("$($file.Name): an UPDATE of $P.ModuleFeature that is not a list of literals"); continue }
                foreach ($id in $ids) {
                    if (-not $rows.ContainsKey($id)) { continue }
                    foreach ($a in $assign) {
                        $col = $a.Groups[1].Value
                        if ($rows[$id].Contains($col)) { $rows[$id][$col] = Convert-SqlLiteral $a.Groups[2].Value }
                    }
                }
            }
            # (c) DELETE of rows: by literal ids or by the ids staged in a table variable
            foreach ($m in [regex]::Matches($batch, "(?is)\bDELETE\s+(?:\w+\s+)?(?:FROM\s+)?$P\.ModuleFeature(?:\s+AS\s+\w+)?\s+WHERE\s+(?:\w+\.)?Id\s*(?:=\s*(\d+)|IN\s*\(([\d,\s]+)\)|IN\s*\(SELECT\s+Id\s+FROM\s+(@\w+)\))")) {
                $ids = @()
                if ($m.Groups[1].Success) { $ids = @([int]$m.Groups[1].Value) }
                elseif ($m.Groups[2].Success) { $ids = @($m.Groups[2].Value -split ',' | ForEach-Object { [int]$_.Trim() }) }
                else {
                    $var = [regex]::Escape($m.Groups[3].Value)
                    $stage = [regex]::Match($batch, "(?is)INSERT\s+INTO\s+$var\s*\(Id\)\s*VALUES\s*((?:\(\s*\d+\s*\)\s*,?\s*)+)")
                    if ($stage.Success) { $ids = @([regex]::Matches($stage.Groups[1].Value, '\d+') | ForEach-Object { [int]$_.Value }) }
                    else { $warnings.Add("$($file.Name): a DELETE from $P.ModuleFeature by a staged id list that was not found") }
                }
                foreach ($id in $ids) { [void]$rows.Remove($id) }
            }
        }
    }
    return [pscustomobject]@{ Rows = @($rows.Values | Sort-Object { [int]$_.SortOrder }, { [int]$_.Id }); Warnings = $warnings }
}

# The connection string of a live database: the Windows sign-in, or a SQL login when -SqlUser is given (its password comes only from the environment variable SQLCMDPASSWORD, never from a parameter or a file).
function Get-ConnectionString([string]$Srv, [string]$Db) {
    $auth = 'Integrated Security=True'
    if (-not [string]::IsNullOrWhiteSpace($SqlUser)) {
        if ([string]::IsNullOrEmpty($env:SQLCMDPASSWORD)) { throw '-SqlUser needs the password in the environment variable SQLCMDPASSWORD.' }
        $auth = "User Id=$SqlUser;Password=$($env:SQLCMDPASSWORD)"
    }
    return "Server=$Srv;Database=$Db;$auth;TrustServerCertificate=True;Encrypt=True;Application Name=AIKnowledgeExtractor"
}

# The same rows from a live database: a read only SELECT.
function Get-MenuFromDatabase([string]$Srv, [string]$Db, [string]$P) {
    $cs = Get-ConnectionString $Srv $Db
    $cn = New-Object System.Data.SqlClient.SqlConnection $cs
    $cn.Open()
    try {
        $cmd = $cn.CreateCommand(); $cmd.CommandText = "SELECT Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, CAST(IsActive AS int) AS IsActive FROM $P.ModuleFeature ORDER BY SortOrder, Id"
        $rd = $cmd.ExecuteReader(); $out = @()
        while ($rd.Read()) {
            $out += [ordered]@{ Id = [int]$rd['Id']; ParentId = $(if ($rd['ParentId'] -is [DBNull]) { $null } else { [int]$rd['ParentId'] }); Title = [string]$rd['Title']; Kind = [int]$rd['Kind']
                                RoutePath = $(if ($rd['RoutePath'] -is [DBNull]) { $null } else { [string]$rd['RoutePath'] }); Icon = $(if ($rd['Icon'] -is [DBNull]) { $null } else { [string]$rd['Icon'] })
                                SortOrder = [int]$rd['SortOrder']; IsActive = [int]$rd['IsActive'] }
        }
        $rd.Close()
        return [pscustomobject]@{ Rows = $out; Warnings = (New-Object System.Collections.Generic.List[string]) }
    } finally { $cn.Close() }
}

# ==== source 2 and 5: the frontend ==============================================================================================================================================

$script:StdFolders = @('pages', 'hooks', 'services', 'routes', 'types', 'utils', 'validators', 'components', 'partials', 'constants', 'config', 'index.ts', 'index.tsx')

# The module root of a file under src/modules: the folders before the first standard folder (modules/ministries/ministries/pages/X.tsx -> ministries/ministries).
function Get-ModuleRoot([string]$Rel) {
    $seg = $Rel.Split('/'); $out = @()
    for ($i = 0; $i -lt $seg.Count - 1; $i++) { if ($script:StdFolders -contains $seg[$i]) { break }; $out += $seg[$i] }
    return ($out -join '/')
}

# Reads every .ts / .tsx file of the portal's frontend modules once, and the numeric limit constants and file limit constants of the validators.
function Get-FrontendIndex([string]$Root, [string]$P) {
    $base = Join-Path $Root ("Source\Frontend\" + $P.ToLowerInvariant() + "\src\modules")
    $files = New-Object System.Collections.Generic.List[object]
    foreach ($f in (Get-ChildItem -LiteralPath $base -Recurse -File | Where-Object { $_.Extension -in '.ts', '.tsx' })) {
        $rel = $f.FullName.Substring($base.Length + 1).Replace('\', '/')
        $files.Add([pscustomobject]@{ Rel = $rel; Root = (Get-ModuleRoot $rel); Text = (Read-Text $f.FullName) })
    }
    $limits = @{}
    $fileRules = @{}   # root -> list of file rules
    foreach ($f in $files) {
        foreach ($m in [regex]::Matches($f.Text, '(?s)export\s+const\s+([A-Z][A-Z0-9_]*?_LIMITS)\s*=\s*Object\.freeze\(\{(.*?)\}\s*as\s+const\)')) {
            $name = $m.Groups[1].Value; $body = $m.Groups[2].Value
            foreach ($kv in [regex]::Matches($body, '(\w+)\s*:\s*(\d+)\s*(?=,|$|\r|\n)')) { $limits["$name.$($kv.Groups[1].Value)"] = [int]$kv.Groups[2].Value }
            if ($name -match '(FILE|SIGNATURE|IMPORT)_LIMITS$' -or $body -match 'maxSizeMb') {
                $kindBase = ($name -replace '_(FILE|SIGNATURE|IMPORT)_LIMITS$', '' -replace '_LIMITS$', '').ToLowerInvariant().Replace('_', '-')
                if ($name -match 'SIGNATURE_LIMITS$') { $kindBase = "$kindBase-signature" }
                if ($name -match 'IMPORT_LIMITS$') { $kindBase = "$kindBase-import" }
                $rules = New-Object System.Collections.Generic.List[object]
                if ($body -match 'maxSizeMb\s*:\s*(\d+)' -and $body -notmatch '(?s)\w+\s*:\s*\{\s*maxSizeMb') {
                    $rules.Add([pscustomobject]@{ Code = $kindBase; Kind = $kindBase; Body = $body })
                } else {
                    foreach ($n in [regex]::Matches($body, '(?s)(\w+)\s*:\s*\{([^{}]*)\}')) {
                        $sub = ConvertTo-Slug ([regex]::Replace($n.Groups[1].Value, '([a-z])([A-Z])', '$1-$2'))
                        $rules.Add([pscustomobject]@{ Code = "$kindBase-$sub"; Kind = $sub; Body = $n.Groups[2].Value })
                    }
                }
                foreach ($r in $rules) {
                    $mb = [regex]::Match($r.Body, 'maxSizeMb\s*:\s*(\d+)'); $ext = [regex]::Match($r.Body, "extensions\s*:\s*\[([^\]]*)\]")
                    if (-not $mb.Success -or -not $ext.Success) { continue }
                    $exts = @([regex]::Matches($ext.Groups[1].Value, "['""]([A-Za-z0-9]+)['""]") | ForEach-Object { $_.Groups[1].Value.ToLowerInvariant() })
                    $cnt = [regex]::Match($r.Body, '(?:maxCount|maxFiles|maxImages)\s*:\s*(\d+)')
                    if (-not $fileRules.ContainsKey($f.Rel)) { $fileRules[$f.Rel] = New-Object System.Collections.Generic.List[object] }
                    $fileRules[$f.Rel].Add([ordered]@{ code = $r.Code; kind = $r.Kind; extensions = ($exts -join ','); maxMb = [int]$mb.Groups[1].Value; required = $false; maxCount = $(if ($cnt.Success) { [math]::Min(255, [int]$cnt.Groups[1].Value) } else { 1 }) })
                }
            }
        }
    }
    $byKey = @{}
    foreach ($f in $files) { $byKey[($f.Rel -replace '\.tsx?$', '')] = $f }
    return [pscustomobject]@{ Files = $files; Limits = $limits; FileRules = $fileRules; ByKey = $byKey }
}

# The attribute text of a JSX opening tag that starts at $Start (just after "<Name"): up to the closing > of the tag, braces and quotes balanced.
function Get-JsxAttributeText([string]$Text, [int]$Start) {
    $depth = 0; $quote = [char]0; $i = $Start
    while ($i -lt $Text.Length) {
        $c = $Text[$i]
        if ($quote -ne [char]0) { if ($c -eq $quote -and $Text[$i - 1] -ne '\') { $quote = [char]0 } }
        elseif ($c -eq '"' -or $c -eq "'" -or $c -eq '`') { $quote = $c }
        elseif ($c -eq '{') { $depth++ }
        elseif ($c -eq '}') { $depth-- }
        elseif ($c -eq '>' -and $depth -le 0 -and $Text[$i - 1] -ne '=') { return $Text.Substring($Start, $i - $Start) }
        $i++
    }
    return $null
}

$script:ControlTypes = @{
    FormTextField = 'Text'; FormSelect = 'Select'; FormTextarea = 'Text'; FormSwitch = 'Boolean'; FormMultiSelect = 'MultiSelect'; FormRadioGroup = 'Choice'
    FormRichTextEditor = 'RichText'; FormCheckbox = 'Boolean'; FormCheckboxGroup = 'MultiSelect'; FormTagInput = 'Tags'
}

# Sensitivity of a field (0 none, 1 personal, 2 sensitive, 3 restricted). The sources do not state it: this is a small, explicit, protective keyword table on the label and the name.
function Get-FieldSensitivity([string]$Label, [string]$Name) {
    $t = ("$Label $Name").ToLowerInvariant()
    if ($t -match 'password|passcode|secret|token|\bssn\b|social security|tax id|bank|account number|card number|routing|iban|pin code') { return 3 }
    if ($t -match 'health|medical|disabilit|confession|annulment|marital|religion|ethnic|crime|police') { return 2 }
    if ($t -match 'e-?mail|phone|mobile|telephone|address|street|zip|postal|birth|dob|\bage\b|gender|\bsex\b|passport|license') { return 1 }
    return 0
}

# ==== source 3: the backend =====================================================================================================================================================

# The text of the body of the first "static class {Name}" block (braces balanced, quotes respected) in $Text, or $null.
function Get-ClassBody([string]$Text, [string]$Name) {
    $m = [regex]::Match($Text, "static\s+class\s+$Name\s*\{")
    if (-not $m.Success) { return $null }
    $depth = 1; $i = $m.Index + $m.Length; $start = $i; $inStr = $false
    while ($i -lt $Text.Length -and $depth -gt 0) {
        $c = $Text[$i]
        if ($inStr) { if ($c -eq '\') { $i++ } elseif ($c -eq '"') { $inStr = $false } }
        elseif ($c -eq '"') { $inStr = $true }
        elseif ($c -eq '/' -and $Text[$i + 1] -eq '/') { while ($i -lt $Text.Length -and $Text[$i] -ne "`n") { $i++ } }
        elseif ($c -eq '{') { $depth++ }
        elseif ($c -eq '}') { $depth-- }
        $i++
    }
    return $Text.Substring($start, $i - $start - 1)
}

# C# string constants of a block: "Name" -> value (literals joined by +; escapes \" and \\ resolved; nameof(X) gives X).
function Get-ConstStrings([string]$Body, [string]$Prefix) {
    $map = @{}
    foreach ($m in [regex]::Matches($Body, '(?s)const\s+string\s+(\w+)\s*=\s*((?:"(?:[^"\\]|\\.)*"\s*\+?\s*|nameof\(\w+\)\s*)+);')) {
        $expr = $m.Groups[2].Value; $val = New-Object System.Text.StringBuilder
        foreach ($l in [regex]::Matches($expr, '"((?:[^"\\]|\\.)*)"')) { [void]$val.Append(($l.Groups[1].Value -replace '\\(["\\])', '$1')) }
        if ($expr -match '^nameof\(') { [void]$val.Append($m.Groups[1].Value) }
        $map["$Prefix$($m.Groups[1].Value)"] = $val.ToString()
    }
    return $map
}

function Get-BackendIndex([string]$Root, [string]$P) {
    $svc = Join-Path $Root "Source\Backend\src\Services\$P"
    $features = @{}
    foreach ($m in [regex]::Matches((Read-Text (Join-Path $svc "CatholicConnect.$P.Application\Constants\${P}Feature.cs")), '(?m)^\s*(\w+)\s*=\s*(\d+),?\s*$')) { $features[$m.Groups[1].Value] = [int]$m.Groups[2].Value }
    # action name constants of ApiActionName.{Portal}
    $actionNames = @{}
    $an = Read-Text (Join-Path $Root 'Source\Backend\src\Shared\CatholicConnect.Unified\ApiActionName.cs')
    $anBody = Get-ClassBody $an $P
    if ($anBody) { $actionNames = Get-ConstStrings $anBody '' }
    # swagger text: "Class.Const" -> text
    $swagger = @{}
    $swText = Read-Text (Join-Path $svc "CatholicConnect.$P.API\Constants\${P}SwaggerOperationDocs.cs")
    foreach ($cm in [regex]::Matches($swText, 'public\s+static\s+class\s+(\w+)\s*\{')) {
        if ($cm.Groups[1].Value -eq "${P}SwaggerOperationDocs") { continue }
        $b = Get-ClassBody $swText $cm.Groups[1].Value
        if ($b) { foreach ($kv in (Get-ConstStrings $b "$($cm.Groups[1].Value).").GetEnumerator()) { $swagger[$kv.Key] = $kv.Value } }
    }
    # controllers: every class of the Controllers folder is read; an abstract base class (ActivityControllerBase) holds actions that each concrete controller deriving from it serves under its own name
    $unresolved = New-Object System.Collections.Generic.List[string]
    $controllers = New-Object System.Collections.Generic.List[object]
    $dir = Join-Path $svc "CatholicConnect.$P.API\Controllers"
    $featRx = "\[FeatureAccess\(\s*${P}Feature\.(\w+)(?:\s*,\s*${P}Feature\.(\w+))?(?:\s*,\s*(ReadIsEnough|WriteRequired)\s*=\s*true)?\s*\)\]"
    $classes = [ordered]@{}
    foreach ($file in (Get-ChildItem -LiteralPath $dir -Recurse -Filter '*.cs' | Sort-Object FullName)) {
        $text = Read-Text $file.FullName
        $cms = @([regex]::Matches($text, '(?m)^\s*public\s+(abstract\s+|sealed\s+)?class\s+(\w+)\s*(?:\((?:[^()]|\([^()]*\))*\))?\s*:\s*(\w+)'))
        for ($ci = 0; $ci -lt $cms.Count; $ci++) {
            $cm = $cms[$ci]; $cname = $cm.Groups[2].Value
            if ($cname -notmatch 'Controller') { continue }
            $pre = $text.Substring(0, $cm.Index)
            $docEnd = $pre.LastIndexOf('///'); if ($docEnd -ge 0) { $docEnd = $pre.IndexOf("`n", $docEnd) } else { $docEnd = 0 }
            $classAttrs = $pre.Substring([math]::Max(0, $docEnd))
            $fm = [regex]::Match($classAttrs, $featRx)
            $desc = $null
            $tm = [regex]::Match($classAttrs, 'SwaggerTag\(\s*([\w.]+)\s*\)')
            if ($tm.Success) { $key = $tm.Groups[1].Value -replace "^${P}SwaggerOperationDocs\.", ''; if ($swagger.ContainsKey($key)) { $desc = $swagger[$key] } }
            $rec = [pscustomobject]@{ Name = $cname; Abstract = $cm.Groups[1].Value.Trim() -eq 'abstract'; Base = $cm.Groups[3].Value; Feature = $(if ($fm.Success) { $fm.Groups[1].Value } else { $null }); AlsoFeature = $(if ($fm.Success -and $fm.Groups[2].Success) { $fm.Groups[2].Value } else { $null })
                                      ReadEnough = ($fm.Success -and $fm.Groups[3].Value -eq 'ReadIsEnough'); WriteReq = ($fm.Success -and $fm.Groups[3].Value -eq 'WriteRequired'); Anon = [bool]($classAttrs -match '\[AllowAnonymous\]')
                                      Description = $desc; File = $file.FullName.Substring($Root.Length + 1); Raw = (New-Object System.Collections.Generic.List[object]) }
            $end = if ($ci + 1 -lt $cms.Count) { $cms[$ci + 1].Index } else { $text.Length }
            $body = $text.Substring($cm.Index, $end - $cm.Index)
            foreach ($am in [regex]::Matches($body, 'public\s+(?:async\s+)?Task<\w+>\s+(\w+)\s*\(((?:[^()]|\([^()]*\))*)\)')) {
                $pre2 = $body.Substring([math]::Max(0, $am.Index - 3000), [math]::Min(3000, $am.Index))
                $cut = 0
                $d = $pre2.LastIndexOf('///'); if ($d -ge 0) { $d = $pre2.IndexOf("`n", $d); if ($d -gt $cut) { $cut = $d } }
                $b = $pre2.LastIndexOf("`n        }"); if ($b -gt $cut) { $cut = $b }
                $attrs = $pre2.Substring($cut)
                $hm = [regex]::Match($attrs, '\[Http(Get|Post|Put|Delete|Patch)\b')
                if (-not $hm.Success) { continue }
                $aname = $am.Groups[1].Value
                $nm = [regex]::Match($attrs, '\[ActionName\(\s*(?:ApiActionName\.\w+\.(\w+)|"([^"]+)")\s*\)\]')
                if ($nm.Success) { $aname = $nm.Groups[1].Value + $nm.Groups[2].Value }
                $summary = $null; $descr = $null
                $sm = [regex]::Match($attrs, 'SwaggerOperation\(([^\]]*)\)\]')
                if ($sm.Success) {
                    $sk = [regex]::Match($sm.Groups[1].Value, 'Summary\s*=\s*(?:([\w.]+)|"((?:[^"\\]|\\.)*)")')
                    $dk = [regex]::Match($sm.Groups[1].Value, 'Description\s*=\s*(?:([\w.]+)|"((?:[^"\\]|\\.)*)")')
                    if ($sk.Success) { if ($sk.Groups[2].Success) { $summary = $sk.Groups[2].Value } else { $k = $sk.Groups[1].Value -replace "^${P}SwaggerOperationDocs\.", ''; if ($swagger.ContainsKey($k)) { $summary = $swagger[$k] } else { $unresolved.Add("$cname.$aname summary $k") } } }
                    if ($dk.Success) { if ($dk.Groups[2].Success) { $descr = $dk.Groups[2].Value } else { $k = $dk.Groups[1].Value -replace "^${P}SwaggerOperationDocs\.", ''; if ($swagger.ContainsKey($k)) { $descr = $swagger[$k] } else { $unresolved.Add("$cname.$aname description $k") } } }
                }
                $afm = [regex]::Match($attrs, $featRx)
                $dto = $null
                $dm = [regex]::Match($am.Groups[2].Value, '\[From(?:Body|Form)[^\]]*\]\s*(\w+)\s+\w+'); if (-not $dm.Success) { $dm = [regex]::Match($am.Groups[2].Value, '\[FromQuery[^\]]*\]\s*([A-Z]\w+)\s+\w+') }
                if ($dm.Success) { $dto = $dm.Groups[1].Value }
                $rec.Raw.Add([pscustomobject]@{ Action = $aname; Method = $hm.Groups[1].Value.ToUpperInvariant(); Dto = $dto; Summary = $summary; Description = $descr; OwnFeature = $afm.Success
                                                Feature = $(if ($afm.Success) { $afm.Groups[1].Value } else { $null }); Also = $(if ($afm.Success -and $afm.Groups[2].Success) { $afm.Groups[2].Value } else { $null })
                                                ReadEnough = ($afm.Success -and $afm.Groups[3].Value -eq 'ReadIsEnough'); WriteReq = ($afm.Success -and $afm.Groups[3].Value -eq 'WriteRequired'); Anon = [bool]($attrs -match '\[AllowAnonymous\]') })
            }
            $classes[$cname] = $rec
        }
    }
    $endpoints = New-Object System.Collections.Generic.List[object]
    foreach ($c in $classes.Values) {
        if ($c.Abstract -or $c.Name -notmatch 'Controller$') { continue }
        $cname = $c.Name -replace 'Controller$', ''
        $chain = New-Object System.Collections.Generic.List[object]; $cur = $c; $n = 0
        while ($cur -and $n -lt 6) { $chain.Insert(0, $cur); $cur = if ($classes.Contains($cur.Base)) { $classes[$cur.Base] } else { $null }; $n++ }
        $controllers.Add([pscustomobject]@{ Name = $cname; Feature = $c.Feature; Description = $c.Description; File = $c.File })
        $seenAction = @{}
        foreach ($k in $chain) {
            foreach ($r in $k.Raw) {
                if ($seenAction.ContainsKey($r.Action)) { continue }; $seenAction[$r.Action] = $true
                $feature = $c.Feature; $also = $c.AlsoFeature; $readEnough = $c.ReadEnough; $writeReq = $c.WriteReq
                if ($r.OwnFeature) { $feature = $r.Feature; $also = $r.Also; $readEnough = $r.ReadEnough; $writeReq = $r.WriteReq }
                $endpoints.Add([pscustomobject]@{
                    Code = "$cname.$($r.Action)"; Controller = $cname; Dto = $r.Dto; Action = $r.Action; Method = $r.Method; Route = "/api/v1/$cname/$($r.Action)"; Summary = $r.Summary; Description = $r.Description
                    Feature = $feature; AlsoFeature = $also; ReadIsEnough = $readEnough; WriteRequired = $writeReq; Anonymous = ($c.Anon -or $r.Anon)
                    ControllerDescription = $c.Description
                })
            }
        }
    }
    return [pscustomobject]@{ Features = $features; Endpoints = $endpoints; Controllers = $controllers; Unresolved = $unresolved; ActionNames = $actionNames }
}

# Verb, required right, risk, confirmation and destructive flag of an endpoint, from its HTTP method, its action name and its Swagger text (rules in the summary of the script).
function Get-ActionClass($Ep) {
    $n = $Ep.Action
    $readName = $n -match '^(Get|List|Search|Export|Download|Preview|Check|Validate|Find|Lookup|Count|View|Load|Generate|Print)'
    $verb = 'update'
    if ($Ep.Method -eq 'GET' -or $readName) { $verb = 'read' }
    elseif ($n -match '^(Delete|Remove|Deactivate|Archive|Withdraw|Cancel|Void|Discard|Close|Reject)') { $verb = 'delete' }
    elseif ($n -match '^(Approve|Accept|Decline|Publish|Review)') { $verb = 'approve' }
    elseif ($n -match '^(Add|Create|Save|Import|Upload|Register|Submit|Send|Invite|Copy|Clone)') { $verb = 'create' }
    $right = 2
    if ($Ep.Method -eq 'GET') { $right = $(if ($Ep.WriteRequired) { 2 } else { 1 }) }
    elseif ($Ep.ReadIsEnough) { $right = 1 }
    if ($verb -ne 'read' -and $right -eq 1) { $right = 2 }
    $text = "$($Ep.Summary) $($Ep.Description)"
    $destructive = ($verb -eq 'delete') -and ($text -match '(?i)permanent|and its files?\b|removes? (the )?(files?|attachments?)|files? of (its|the) attachments?|delete[sd]? .*\bfiles?\b')
    $risk = switch ($verb) { 'read' { 0 } 'delete' { 2 } default { 1 } }
    return [pscustomobject]@{ Verb = $verb; Right = $right; Risk = $risk; Confirm = ($verb -ne 'read'); Destructive = [bool]$destructive }
}

# ==== source 4: messages ========================================================================================================================================================

# The user-facing message constants of the Application project's catalogs ({Portal}Messages and the store payment catalog) as glossary terms.
function Get-MessageTerms([string]$Root, [string]$P) {
    $dir = Join-Path $Root "Source\Backend\src\Services\$P\CatholicConnect.$P.Application\Constants"
    $terms = @{}; $termList = New-Object System.Collections.Generic.List[object]; $skipped = 0; $files = New-Object System.Collections.Generic.List[string]
    foreach ($f in (Get-ChildItem -LiteralPath $dir -Filter '*MessageCatalog.cs')) {
        $text = Read-Text $f.FullName
        $files.Add($f.Name)
        foreach ($cm in [regex]::Matches($text, 'public\s+static\s+class\s+(\w+)\s*\{')) {
            if ($cm.Groups[1].Value -match 'LogMessages|ErrorCodes') { continue }
            $body = Get-ClassBody $text $cm.Groups[1].Value
            if (-not $body) { continue }
            foreach ($m in [regex]::Matches($body, '(?s)(?:///\s*<summary>(.*?)</summary>\s*)?public\s+const\s+string\s+(\w+)\s*=\s*((?:"(?:[^"\\]|\\.)*"\s*\+?\s*)+);')) {
                $val = New-Object System.Text.StringBuilder
                foreach ($l in [regex]::Matches($m.Groups[3].Value, '"((?:[^"\\]|\\.)*)"')) { [void]$val.Append(($l.Groups[1].Value -replace '\\(["\\])', '$1')) }
                $term = Format-PackText $val.ToString() 200
                if (-not $term -or $term.EndsWith('...') -or $term -match '\{\d') { $skipped++; continue }
                if ($terms.ContainsKey($term)) { continue }
                $meaning = $null
                if ($m.Groups[1].Success) { $meaning = Format-PackText (((($m.Groups[1].Value -replace '(?m)^\s*///', '') -replace '<[^>]+>', '') -replace '&lt;', '<' -replace '&gt;', '>') -replace '&amp;', '&') 500 }
                $terms[$term] = $true; $termList.Add([ordered]@{ termEn = $term; termEs = ""; meaningEn = $meaning; synonyms = $null })
            }
        }
    }
    return [pscustomobject]@{ Terms = $termList; Skipped = $skipped; Files = $files }
}

# ==== merge: the catalog ========================================================================================================================================================

# The Swagger description as a note: whole clauses only (cut at the last "; " or ", " that fits), the text unchanged otherwise.
function Get-ShortNote([string]$Text, [int]$Max) {
    $t = Format-PackText $Text 2000
    if (-not $t -or $t.Length -le $Max) { return $t }
    $cut = $t.Substring(0, $Max)
    $i = [math]::Max($cut.LastIndexOf('; '), $cut.LastIndexOf('. '))
    if ($i -gt 40) { return $cut.Substring(0, $i).TrimEnd(' ', ';', '.') + '.' }
    $i = $cut.LastIndexOf(' ')
    return $cut.Substring(0, $i).TrimEnd(' ', ',', ';') + '...'
}

function Get-HumanName([string]$Name) { return ([regex]::Replace($Name, '([a-z0-9])([A-Z])', '$1 $2')) }

# ==== v2 sources: routes, the call graph, form rules, backend validators ======================================================================================================

$script:ExcludedRoots = '^(authentication|auto-login|cfr-launch|password-reset|public-registration|ai-assistant)'

# The file a relative ('./x', '../x') or '@modules/x' import names, or $null (another package, '@app', a file outside src/modules).
function Resolve-ImportFile($Index, [string]$FromRel, [string]$Spec) {
    $key = $null
    if ($Spec.StartsWith('@modules/')) { $key = $Spec.Substring(9) }
    elseif ($Spec.StartsWith('.')) {
        $parts = New-Object System.Collections.Generic.List[string]
        $segs = $FromRel.Split('/'); for ($i = 0; $i -lt $segs.Count - 1; $i++) { $parts.Add($segs[$i]) }
        foreach ($s in $Spec.Split('/')) {
            if ($s -eq '.' -or $s -eq '') { continue }
            if ($s -eq '..') { if ($parts.Count -gt 0) { $parts.RemoveAt($parts.Count - 1) } } else { $parts.Add($s) }
        }
        $key = $parts -join '/'
    } else { return $null }
    foreach ($k in @($key, "$key/index")) { if ($Index.ByKey.ContainsKey($k)) { return $Index.ByKey[$k] } }
    return $null
}

# The files reachable from $Start through relative imports, restricted to the paths that match $Keep (breadth first, at most $MaxDepth import steps).
function Get-ImportClosure($Index, $Start, [string]$Keep, [int]$MaxDepth) {
    $seen = @{ $Start.Rel = $true }; $order = New-Object System.Collections.Generic.List[object]; $order.Add($Start)
    $queue = New-Object System.Collections.Queue; $queue.Enqueue(@($Start, 0))
    while ($queue.Count -gt 0) {
        $item = $queue.Dequeue(); $f = $item[0]; $d = [int]$item[1]
        if ($d -ge $MaxDepth) { continue }
        foreach ($m in [regex]::Matches($f.Text, "(?:from|import\()\s*'([^']+)'")) {
            $t = Resolve-ImportFile $Index $f.Rel $m.Groups[1].Value
            if ($null -eq $t -or $seen.ContainsKey($t.Rel) -or $t.Rel -notmatch $Keep) { continue }
            $seen[$t.Rel] = $true; $order.Add($t); $queue.Enqueue(@($t, $d + 1))
        }
    }
    return , $order.ToArray()
}

# Every route of the portal's modules (a routes.tsx / routes/index.tsx file): the path, the page file its lazy import names (an alias such as `const formPage = async () => ...` is followed), the
# module root and the routes file. The paths of PENDING_PATHS are the Coming Soon placeholders. A `path:` the reader could not parse is counted in Unparsed.
function Get-FrontendRoutes($Index) {
    $routes = New-Object System.Collections.Generic.List[object]; $unparsed = 0
    $aliasRx = [regex]"const\s+(\w+)\s*=\s*async\s*\(\)\s*=>\s*\(\{\s*Component:\s*\(await import\('([^']+)'\)\)\.default\s*\}\)"
    $entryRx = [regex]"\{\s*(?:path:\s*(?:'([^']*)'|([A-Za-z_][\w.]*(?:\.slice\(1\))?))|(index):\s*true)\s*,\s*lazy:\s*(?:(\w+)|async\s*\(\)\s*=>\s*\(\{\s*Component:\s*\(await import\('([^']+)'\)\)\.default\s*\}\))\s*\}"
    foreach ($f in $Index.Files) {
        if ($f.Rel -notmatch '(^|/)routes(/index)?\.tsx?$' -or $f.Root -match $script:ExcludedRoots) { continue }
        $alias = @{}; foreach ($m in $aliasRx.Matches($f.Text)) { $alias[$m.Groups[1].Value] = $m.Groups[2].Value }
        $found = 0
        foreach ($m in $entryRx.Matches($f.Text)) {
            $g = $m.Groups; $path = $null
            if ($g[3].Success) { $path = '' }
            elseif ($g[1].Success) { $path = $g[1].Value }
            else {
                $expr = $g[2].Value -replace '\.slice\(1\)$', ''; $parts = $expr -split '\.'; $key = $parts[-1]; $values = @()
                $defining = $Index.Files | Where-Object { $parts[0] -cmatch '^[A-Z][A-Z0-9_]+$' -and $_.Text -match "\b$([regex]::Escape($parts[0]))\s*=\s*(?:Object\.freeze\()?\{" } | Select-Object -First 1
                if ($parts.Count -eq 1 -and $parts[0] -cmatch '^[A-Z][A-Z0-9_]+$') {
                    foreach ($x in $Index.Files) { $cm = [regex]::Match($x.Text, "\b$([regex]::Escape($parts[0]))\s*(?::\s*string)?\s*=\s*'([^']+)'"); if ($cm.Success) { $values = @($cm.Groups[1].Value); break } }
                }
                if ($parts.Count -ge 2 -and $defining) {
                    $body = [regex]::Match($defining.Text, "\b$([regex]::Escape($parts[0]))\s*=\s*(?:Object\.freeze\()?\{(.*?)\}\s*(?:as\s+const)?\)?").Groups[1].Value
                    $km = [regex]::Match($body, "\b$([regex]::Escape($key))\s*:\s*'([^']+)'"); if ($km.Success) { $values = @($km.Groups[1].Value) }
                }
                if ($values.Count -eq 0) {
                    # a variable such as `kind.paths.list`: every `paths: { list: '..' }` of the module root (one route per entry)
                    $values = @($Index.Files | Where-Object { $_.Root -eq $f.Root } | ForEach-Object { [regex]::Matches($_.Text, "paths:\s*\{[^}]*\b$([regex]::Escape($key))\s*:\s*'([^']+)'") } | ForEach-Object { $_.Groups[1].Value })
                }
                if ($values.Count -eq 0) {
                    # a kind table written one property per line (`path: '/x'` at the indent of a table row)
                    $values = @($Index.Files | Where-Object { $_.Root -eq $f.Root } | ForEach-Object { [regex]::Matches($_.Text, "(?m)^\s{2,6}$([regex]::Escape($key)):\s*'(/[^']+)'") } | ForEach-Object { $_.Groups[1].Value })
                }
                if ($values.Count -eq 0) { foreach ($x in $Index.Files) { $cm = [regex]::Match($x.Text, "\b$([regex]::Escape($key))\s*:\s*'([^']+)'"); if ($cm.Success) { $values = @($cm.Groups[1].Value); break } } }
                $spec2 = if ($g[5].Success) { $g[5].Value } elseif ($alias.ContainsKey($g[4].Value)) { $alias[$g[4].Value] } else { $null }
                $target2 = if ($spec2) { Resolve-ImportFile $Index $f.Rel $spec2 } else { $null }
                foreach ($v in $values) { $routes.Add([pscustomobject]@{ Route = '/' + $v.Trim('/'); File = $target2; RoutesFile = $f.Rel; Root = $f.Root; Placeholder = $false }); $found++ }
                continue
            }
            if ($null -eq $path) { continue }
            $spec = if ($g[5].Success) { $g[5].Value } elseif ($alias.ContainsKey($g[4].Value)) { $alias[$g[4].Value] } else { $null }
            $target = if ($spec) { Resolve-ImportFile $Index $f.Rel $spec } else { $null }
            $route = '/' + $path.Trim('/')
            $routes.Add([pscustomobject]@{ Route = $route; File = $target; RoutesFile = $f.Rel; Root = $f.Root; Placeholder = $false }); $found++
        }
        if ($f.Text -match 'congregationRecordPath\(') {
            # the record forms of the congregation pages: /{mode}-{detail path}-{form} for every kind, mode and form (CONGREGATION_RECORD_FORMS), the page of each form from RECORD_PAGES
            $utilText = ($Index.Files | Where-Object { $_.Root -eq $f.Root -and $_.Rel -match '/utils/' } | ForEach-Object { $_.Text }) -join "`n"
            $details = @([regex]::Matches($utilText, "(?m)^\s{2,6}detailPath:\s*'(/[^']+)'") | ForEach-Object { $_.Groups[1].Value })
            $pagesOf = @{}; foreach ($m in [regex]::Matches($f.Text, "(\w+):\s*async\s*\(\)\s*=>\s*\(\{\s*Component:\s*\(await import\('([^']+)'\)\)\.default")) { $pagesOf[$m.Groups[1].Value] = $m.Groups[2].Value }
            foreach ($m in [regex]::Matches($utilText, "\{\s*form:\s*'(\w+)',\s*modes:\s*\[([^\]]*)\]\s*\}")) {
                $form = $m.Groups[1].Value; $target = if ($pagesOf.ContainsKey($form)) { Resolve-ImportFile $Index $f.Rel $pagesOf[$form] } else { $null }
                foreach ($mode in [regex]::Matches($m.Groups[2].Value, "'(\w+)'")) { foreach ($d in $details) { $routes.Add([pscustomobject]@{ Route = "/$($mode.Groups[1].Value)-$($d.TrimStart('/'))-$form"; File = $target; RoutesFile = $f.Rel; Root = $f.Root; Placeholder = $false }); $found++ } }
            }
        }
        $pm = [regex]::Match($f.Text, '(?s)PENDING_PATHS\s*=\s*\[(.*?)\]\s*as const')
        if ($pm.Success) { foreach ($x in [regex]::Matches(($pm.Groups[1].Value -replace '(?m)//.*$', ''), "'([^']+)'")) { $routes.Add([pscustomobject]@{ Route = '/' + $x.Groups[1].Value.Trim('/'); File = $null; RoutesFile = $f.Rel; Root = $f.Root; Placeholder = $true }); $found++ } }
        $paths = $(if ($pm.Success) { 0 } else { ([regex]::Matches($f.Text, '(?m)^\s*(?:\{\s*)?(?:path|index):')).Count })
        if ($paths -gt $found) { $unparsed += ($paths - $found) }
    }
    return [pscustomobject]@{ Routes = $routes; Unparsed = $unparsed }
}

# ---- the call graph: page -> hook -> service method -> controller action ----------------------------------------------------------------------------------------------------

# service object method -> the endpoint codes (Controller.Action) it calls, from the `route('Action')` helpers of the service files; a call whose controller is chosen at run time is skipped.
function Get-ServiceCallIndex($Index, $KnownEndpoints) {
    $map = @{}
    foreach ($f in ($Index.Files | Where-Object { $_.Rel -match '/services/[^/]+\.ts$' })) {
        $alias = @{}
        foreach ($m in [regex]::Matches($f.Text, "const\s+(\w+)\s*=\s*\(([^)]*)\)\s*=>\s*apiPath\(\s*(?:'\w+'|[\w.]+)\s*,\s*('([\w/]+)'|``([^``]+)``|[^,)]+)\s*,\s*\w+\s*\)")) {
            $params = @($m.Groups[2].Value -split ',' | ForEach-Object { ($_ -split ':')[0].Trim() } | Where-Object { $_ })
            $ctl = $null; $tmpl = $null
            if ($m.Groups[4].Success) { $ctl = $m.Groups[4].Value } elseif ($m.Groups[5].Success) { $tmpl = $m.Groups[5].Value }
            $alias[$m.Groups[1].Value] = [pscustomobject]@{ Controller = $ctl; Template = $tmpl; Params = $params }
        }
        $objs = [regex]::Matches($f.Text, '(?m)^export\s+const\s+(\w+)\s*=\s*\{\s*$')
        foreach ($o in $objs) {
            $start = $o.Index + $o.Length
            $endM = [regex]::Match($f.Text.Substring($start), '(?m)^\}')
            $body = if ($endM.Success) { $f.Text.Substring($start, $endM.Index) } else { $f.Text.Substring($start) }
            $members = [regex]::Matches($body, '(?m)^  (?:async\s+)?(\w+)\s*(?::|\()')
            for ($i = 0; $i -lt $members.Count; $i++) {
                $s = $members[$i].Index; $e = if ($i + 1 -lt $members.Count) { $members[$i + 1].Index } else { $body.Length }
                $block = $body.Substring($s, $e - $s); $codes = New-Object System.Collections.Generic.List[string]
                foreach ($c in [regex]::Matches($block, "\b(\w+)\(\s*(?:([A-Za-z_][\w.\[\]]*|'[\w/]+')\s*,\s*)?'(\w+)'")) {
                    $name = $c.Groups[1].Value
                    if (-not $alias.ContainsKey($name)) { continue }
                    $a = $alias[$name]; $ctl = $a.Controller
                    if (-not $ctl -and $a.Template -and $c.Groups[2].Success -and $c.Groups[2].Value.StartsWith("'")) { $ctl = ($a.Template -replace '\$\{\w+\}', $c.Groups[2].Value.Trim("'")) }
                    if (-not $ctl) { $ctl = '*' }
                    if ($ctl -like 'Legacy/*') { $vm = [regex]::Match($block, 'httpClient\.(get|post|put|delete)'); $codes.Add('LegacyDiocese.ForwardLegacy' + $(if ($vm.Success) { (Get-Culture).TextInfo.ToTitleCase($vm.Groups[1].Value) } else { 'Get' })); continue }
                    $codes.Add(($ctl -replace '/', '') + '.' + $c.Groups[3].Value)
                }
                foreach ($c in [regex]::Matches($block, "apiPath\(\s*(?:'\w+'|[\w.]+)\s*,\s*'([\w/]+)'\s*,\s*'(\w+)'\s*\)")) { $codes.Add(($c.Groups[1].Value -replace '/', '') + '.' + $c.Groups[2].Value) }
                $key = $o.Groups[1].Value + '.' + $members[$i].Groups[1].Value
                $map[$key] = @($codes | Where-Object { $_.StartsWith('*.') -or $KnownEndpoints.ContainsKey($_) } | Select-Object -Unique)
            }
        }
    }
    return $map
}

# hook name -> the service methods ('vicariateService.list') and the other hooks it uses.
function Get-HookIndex($Index) {
    $map = @{}
    foreach ($f in ($Index.Files | Where-Object { $_.Rel -match '/hooks/[^/]+\.tsx?$' })) {
        $starts = [regex]::Matches($f.Text, '(?m)^export\s+(?:default\s+)?(?:async\s+)?(?:const|function)\s+(use\w+)')
        for ($i = 0; $i -lt $starts.Count; $i++) {
            $s = $starts[$i].Index; $e = if ($i + 1 -lt $starts.Count) { $starts[$i + 1].Index } else { $f.Text.Length }
            $block = $f.Text.Substring($s, $e - $s); $name = $starts[$i].Groups[1].Value
            $svc = @([regex]::Matches($block, '\b(\w+Service)\.(\w+)\b') | ForEach-Object { $_.Groups[1].Value + '.' + $_.Groups[2].Value } | Select-Object -Unique)
            $hk = @([regex]::Matches($block, '\b(use[A-Z]\w+)\b') | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -ne $name } | Select-Object -Unique)
            if ($map.ContainsKey($name)) { $map[$name].Services = @($map[$name].Services + $svc | Select-Object -Unique); $map[$name].Hooks = @($map[$name].Hooks + $hk | Select-Object -Unique) }
            else { $map[$name] = [pscustomobject]@{ Services = $svc; Hooks = $hk } }
        }
    }
    return $map
}

# The endpoint codes a set of page files calls: the service methods they name and, through the hooks they use (followed transitively), the service methods of those.
function Get-PageEndpoints($Files, $HookIndex, $ServiceIndex) {
    $codes = New-Object System.Collections.Generic.List[string]; $seenHook = @{}; $stack = New-Object System.Collections.Generic.Stack[string]
    $svcCalls = New-Object System.Collections.Generic.List[string]
    foreach ($f in $Files) {
        foreach ($m in [regex]::Matches($f.Text, '\b(\w+Service)\.(\w+)\b')) { $svcCalls.Add($m.Groups[1].Value + '.' + $m.Groups[2].Value) }
        foreach ($m in [regex]::Matches($f.Text, '\b(use[A-Z]\w+)\b')) { if ($HookIndex.ContainsKey($m.Groups[1].Value)) { $stack.Push($m.Groups[1].Value) } }
    }
    while ($stack.Count -gt 0) {
        $h = $stack.Pop(); if ($seenHook.ContainsKey($h)) { continue }; $seenHook[$h] = $true
        foreach ($s in $HookIndex[$h].Services) { $svcCalls.Add($s) }
        foreach ($x in $HookIndex[$h].Hooks) { if ($HookIndex.ContainsKey($x) -and -not $seenHook.ContainsKey($x)) { $stack.Push($x) } }
    }
    foreach ($s in $svcCalls) { if ($ServiceIndex.ContainsKey($s)) { foreach ($c in $ServiceIndex[$s]) { if (-not $codes.Contains($c)) { $codes.Add($c) } } } }
    return , $codes.ToArray()
}

# ---- form rules: the zod schemas of the validators and the FluentValidation rules of the API -----------------------------------------------------------------------------

# The text of the string constants of the `*_MESSAGES` objects of the frontend validators: 'NAME.key' -> text.
function Get-FrontendMessageIndex($Index) {
    $map = @{}
    foreach ($f in ($Index.Files | Where-Object { $_.Rel -match '/validators/' })) {
        foreach ($m in [regex]::Matches($f.Text, '(?s)export\s+const\s+(\w+)\s*=\s*Object\.freeze\(\{(.*?)\}\s*as\s+const\)')) {
            foreach ($kv in [regex]::Matches($m.Groups[2].Value, "(\w+)\s*:\s*(?:'((?:[^'\\]|\\.)*)'|""((?:[^""\\]|\\.)*)"")")) { $map["$($m.Groups[1].Value).$($kv.Groups[1].Value)"] = ($kv.Groups[2].Value + $kv.Groups[3].Value) -replace "\\'", "'" }
        }
    }
    return $map
}

# One zod chain (the text after `key:`) -> the facts it states: required, max length, kind of value, pattern text, options.
function ConvertFrom-ZodChain([string]$Chain, $Limits, $Msgs) {
    $r = [ordered]@{ required = $false; max = $null; pattern = $null; optional = $false }
    $isNumber = $Chain -match '^z\.(coerce\.)?number'
    $isEnum = $Chain -match '^z\.(enum|nativeEnum)\('
    $isArray = $Chain -match '^z\.array\('
    if ($Chain -match '\.optional\(\)|\.nullable\(\)|\.nullish\(\)|z\.literal\(\s*''''\s*\)') { $r.optional = $true }
    if ($Chain -match '\.nonempty\(' -or ($Chain -match '\.min\(\s*[1-9]' -and -not $isNumber)) { $r.required = $true }
    if (($isEnum -or $isArray) -and $Chain -match '\.min\(\s*[1-9]') { $r.required = $true }
    if ($isEnum -and -not $r.optional) { $r.required = $true }
    if ($r.optional -and $Chain -notmatch '\.min\(\s*[1-9]') { $r.required = $false }
    $res = [regex]::Match($Chain, '\.max\(\s*(\d+|[A-Za-z_][\w.]*)')
    if ($res.Success -and -not $isNumber -and -not $isArray) {
        $v = $res.Groups[1].Value
        if ($v -match '^\d+$') { $r.max = [int]$v } elseif ($Limits.ContainsKey($v)) { $r.max = $Limits[$v] }
    }
    if ($isNumber) {
        $lo = [regex]::Match($Chain, '\.min\(\s*(-?\d+)'); $hi = [regex]::Match($Chain, '\.max\(\s*(-?\d+)')
        if ($lo.Success -and $hi.Success) { $r.pattern = "number $($lo.Groups[1].Value) to $($hi.Groups[1].Value)" }
        elseif ($lo.Success) { $r.pattern = "number from $($lo.Groups[1].Value)" } elseif ($hi.Success) { $r.pattern = "number up to $($hi.Groups[1].Value)" }
        elseif ($Chain -match '\.int\(') { $r.pattern = 'whole number' } else { $r.pattern = 'number' }
    }
    if ($Chain -match 'z\.email\(|\.email\(') { $r.pattern = 'email' }
    elseif ($Chain -match 'z\.url\(|\.url\(') { $r.pattern = 'web address' }
    $rx = [regex]::Match($Chain, '\.regex\(\s*[\w.]+\s*,\s*([\w.]+|''[^'']*'')')
    if ($rx.Success -and -not $r.pattern) {
        $a = $rx.Groups[1].Value
        $txt = if ($a.StartsWith("'")) { $a.Trim("'") } elseif ($Msgs.ContainsKey($a)) { $Msgs[$a] } else { $null }
        $r.pattern = if ($txt) { $txt -replace '\.$', '' } else { 'fixed format' }
    }
    if ($isEnum) {
        $lits = @([regex]::Matches($Chain, '^z\.\w+\(\[([^\]]*)\]') | ForEach-Object { [regex]::Matches($_.Groups[1].Value, "'([^']+)'") | ForEach-Object { $_.Groups[1].Value } })
        if ($lits.Count -gt 0 -and $lits.Count -le 8) { $r.pattern = 'one of: ' + ($lits -join ', ') }
    }
    return $r
}

# schema name -> (field key -> rule) for every exported schema (const or function) of the validator files; the key lines `name: z.xxx(...)` are read with their continuation lines.
function Get-ZodSchemaIndex($Index, $Limits, $Msgs) {
    $schemas = @{}
    foreach ($f in ($Index.Files | Where-Object { $_.Rel -match '/validators/[^/]+\.ts$' })) {
        $heads = [regex]::Matches($f.Text, '(?m)^export\s+(?:const|function)\s+(\w+)')
        for ($i = 0; $i -lt $heads.Count; $i++) {
            $s = $heads[$i].Index; $e = if ($i + 1 -lt $heads.Count) { $heads[$i + 1].Index } else { $f.Text.Length }
            $block = $f.Text.Substring($s, $e - $s); if ($block -notmatch '\bz\.') { continue }
            $lines = $block -split "`n"; $rules = @{}
            for ($j = 0; $j -lt $lines.Count; $j++) {
                $m = [regex]::Match($lines[$j], '^\s+(\w+):\s*(z\.\S.*)$'); if (-not $m.Success) { continue }
                $chain = $m.Groups[2].Value.Trim(); $depth = ([regex]::Matches($chain, '[(\[{]')).Count - ([regex]::Matches($chain, '[)\]}]')).Count; $k = $j
                while ($depth -gt 0 -and $k + 1 -lt $lines.Count) { $k++; $chain += ' ' + $lines[$k].Trim(); $depth = ([regex]::Matches($chain, '[(\[{]')).Count - ([regex]::Matches($chain, '[)\]}]')).Count }
                $chain = $chain.TrimEnd(',', ' ')
                if (-not $rules.ContainsKey($m.Groups[1].Value)) { $rules[$m.Groups[1].Value] = ConvertFrom-ZodChain $chain $Limits $Msgs }
            }
            if ($rules.Count -gt 0) { $schemas[$heads[$i].Groups[1].Value] = $rules }
        }
    }
    return $schemas
}

# ---- the API: limits, DTO parents, FluentValidation rules ----------------------------------------------------------------------------------------------------------------

# 'Class.Const' -> integer for every `public const int` of the service and shared sources; 'Const' alone is also kept when the name is unique.
function Get-BackendLimitIndex([string]$Root, [string]$P) {
    $map = @{}
    $dirs = @((Join-Path $Root "Source\Backend\src\Services\$P"), (Join-Path $Root 'Source\Backend\src\Shared'))
    foreach ($d in $dirs) {
        foreach ($f in (Get-ChildItem -LiteralPath $d -Recurse -Filter '*.cs' -File | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })) {
            $t = Read-Text $f.FullName; if ($t -notmatch 'const\s+(int|byte|short)') { continue }
            $classes = [regex]::Matches($t, 'static\s+class\s+(\w+)')
            foreach ($m in [regex]::Matches($t, 'const\s+(?:int|byte|short)\s+(\w+)\s*=\s*(\d+)\s*;')) {
                $cls = $null; foreach ($c in $classes) { if ($c.Index -lt $m.Index) { $cls = $c.Groups[1].Value } }
                if ($cls) { $map["$cls.$($m.Groups[1].Value)"] = [int]$m.Groups[2].Value }
            }
        }
    }
    return $map
}

# DTO class -> parent class, from the declarations of the service sources.
function Get-DtoParentIndex([string]$Root, [string]$P) {
    $map = @{}
    $dirs = @((Join-Path $Root "Source\Backend\src\Services\$P"), (Join-Path $Root 'Source\Backend\src\Shared\Common'))
    foreach ($f in ($dirs | ForEach-Object { Get-ChildItem -LiteralPath $_ -Recurse -Filter '*.cs' -File } | Where-Object { $_.FullName -notmatch '\\(bin|obj|Validators|Controllers)\\' })) {
        $t = Read-Text $f.FullName
        foreach ($m in [regex]::Matches($t, '(?m)^\s*public\s+(?:sealed\s+|abstract\s+)?class\s+(\w+)\s*:\s*(\w+)\b')) { $map[$m.Groups[1].Value] = $m.Groups[2].Value }
    }
    return $map
}

# validator target class -> (property -> rule) from the AbstractValidator<T> classes of the API: NotEmpty / NotNull (required unless a When or Unless condition applies), MaximumLength, Length, InclusiveBetween,
# EmailAddress; an Include(new Other()) copies the rules of the other validator.
function Get-ValidatorIndex([string]$Root, [string]$P, $Limits) {
    $byClass = @{}; $target = @{}; $includes = @{}
    $dirs = @((Join-Path $Root "Source\Backend\src\Services\$P\CatholicConnect.$P.API\Validators"), (Join-Path $Root 'Source\Backend\src\Shared\Common'))
    $num = { param($v) if ($v -match '^\(?\w*\)?\s*(\d+)$') { return [int]$Matches[1] } elseif ($Limits.ContainsKey($v)) { return $Limits[$v] } else { return $null } }
    foreach ($f in ($dirs | ForEach-Object { Get-ChildItem -LiteralPath $_ -Recurse -Filter '*.cs' -File } | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' -and $_.Name -match 'Validator' })) {
        $t = Read-Text $f.FullName
        $heads = [regex]::Matches($t, 'class\s+(\w+)\s*:\s*AbstractValidator<(\w+)>')
        for ($i = 0; $i -lt $heads.Count; $i++) {
            $s = $heads[$i].Index; $e = if ($i + 1 -lt $heads.Count) { $heads[$i + 1].Index } else { $t.Length }
            $body = $t.Substring($s, $e - $s); $cls = $heads[$i].Groups[1].Value; $rules = @{}
            $target[$cls] = $heads[$i].Groups[2].Value
            $includes[$cls] = @([regex]::Matches($body, 'Include\(\s*new\s+(\w+)\(') | ForEach-Object { $_.Groups[1].Value })
            foreach ($m in [regex]::Matches($body, 'RuleFor\(\s*\w+\s*=>\s*\w+\.(\w+)\s*\)([^;]*);')) {
                $prop = $m.Groups[1].Value; $chain = $m.Groups[2].Value
                if (-not $rules.ContainsKey($prop)) { $rules[$prop] = [ordered]@{ required = $false; conditional = $false; max = $null; min = $null; email = $false; range = $null } }
                $r = $rules[$prop]; $cond = $chain -match '\.(When|Unless)\('
                if ($chain -match '\.(NotEmpty|NotNull)\(') { if ($cond) { $r.conditional = $true } else { $r.required = $true } }
                $mm = [regex]::Match($chain, '\.MaximumLength\(\s*([\w.]+)\s*\)'); if ($mm.Success) { $v = & $num $mm.Groups[1].Value; if ($null -ne $v) { $r.max = $v } }
                $lm = [regex]::Match($chain, '\.Length\(\s*([\w.]+)\s*,\s*([\w.]+)\s*\)'); if ($lm.Success) { $lo = & $num $lm.Groups[1].Value; $hi = & $num $lm.Groups[2].Value; if ($null -ne $hi) { $r.max = $hi }; if ($null -ne $lo -and $lo -gt 0 -and -not $cond) { $r.required = $true; $r.min = $lo } }
                $bm = [regex]::Match($chain, '\.InclusiveBetween\(\s*(?:\(\w+\))?([\w.]+)\s*,\s*(?:\(\w+\))?([\w.]+)\s*\)'); if ($bm.Success) { $lo = & $num $bm.Groups[1].Value; $hi = & $num $bm.Groups[2].Value; if ($null -ne $lo -and $null -ne $hi) { $r.range = "$lo to $hi" } }
                if ($chain -match '\.EmailAddress\(') { $r.email = $true }
            }
            $byClass[$cls] = $rules
        }
    }
    # resolve the includes (a validator may include another that includes another)
    $resolved = @{}
    $resolve = $null
    $resolve = {
        param($cls, $depth)
        $out = @{}
        if ($depth -gt 6 -or -not $byClass.ContainsKey($cls)) { return $out }
        foreach ($inc in $includes[$cls]) { foreach ($kv in (& $resolve $inc ($depth + 1)).GetEnumerator()) { $out[$kv.Key] = $kv.Value } }
        foreach ($kv in $byClass[$cls].GetEnumerator()) { $out[$kv.Key] = $kv.Value }
        return $out
    }
    $byDto = @{}
    foreach ($cls in $byClass.Keys) { $byDto[$target[$cls]] = & $resolve $cls 0 }
    return $byDto
}

# The rules of an endpoint's body DTO: the validator of the DTO, then those of its parent classes (a rule of the derived validator wins).
function Get-DtoRules([string]$Dto, $ValidatorIndex, $DtoParents) {
    $chain = New-Object System.Collections.Generic.List[string]; $c = $Dto; $n = 0
    while ($c -and $n -lt 8) { $chain.Add($c); $c = if ($DtoParents.ContainsKey($c)) { $DtoParents[$c] } else { $null }; $n++ }
    $out = @{}
    for ($i = $chain.Count - 1; $i -ge 0; $i--) { if ($ValidatorIndex.ContainsKey($chain[$i])) { foreach ($kv in $ValidatorIndex[$chain[$i]].GetEnumerator()) { $out[$kv.Key] = $kv.Value } } }
    return $out
}

# ---- the content of one page: fields, columns, filters, buttons ----------------------------------------------------------------------------------------------------------

$script:ControlTypes['FormAddressLines'] = 'Text'
$script:ControlTypes['FormFileDropzone'] = 'File'

# Fields (label, type, required, limits), tabs, list columns, filters and buttons of a page, read from the page file and the components it imports. Required comes from the `required` attribute (a
# `required={!isEdit}` is required in the add form; any other expression is a conditional rule), a maximum length from `maxLength`, and a zod schema named in the files adds what the control does not
# state (min 1 = required, max, a pattern text, the allowed options). The FluentValidation rules of the API are merged afterwards (Merge-BackendRules).
function Get-PageContent($Index, $Files, $ZodSchemas, $StaticOptions, $Consts, $Arrays, [string]$Route) {
    $fields = New-Object System.Collections.Generic.List[object]; $seen = @{}; $dynamic = 0; $unresolved = 0; $srcNames = @{}; $script:NavIndex = $Index; $script:NavRoute = $Route
    $tabs = New-Object System.Collections.Generic.List[string]; $columns = New-Object System.Collections.Generic.List[string]
    $filters = New-Object System.Collections.Generic.List[string]; $buttons = New-Object System.Collections.Generic.List[string]; $rowMenu = New-Object System.Collections.Generic.List[string]
    $allText = ($Files | ForEach-Object { $_.Text }) -join "`n"
    # the zod schemas the page uses (named in its files)
    $zod = @{}
    foreach ($kv in $ZodSchemas.GetEnumerator()) {
        if ($allText -match "\b$([regex]::Escape($kv.Key))\b") { foreach ($rk in $kv.Value.GetEnumerator()) { if (-not $zod.ContainsKey($rk.Key)) { $zod[$rk.Key] = $rk.Value } elseif ($rk.Value.required) { $zod[$rk.Key] = $rk.Value } } }
    }
    foreach ($f in ($Files | Where-Object { $_.Rel -match '\.tsx$' })) {
        foreach ($m in [regex]::Matches($f.Text, '<(Form[A-Za-z]+)(?=[\s/>])')) {
            $ctl = $m.Groups[1].Value
            if (-not $script:ControlTypes.ContainsKey($ctl)) { continue }
            $attr = Get-JsxAttributeText $f.Text ($m.Index + $m.Length)
            if ($null -eq $attr) { continue }
            $sn = [regex]::Match($attr, "\b(?:name|name1)=(?:""([^""]+)""|\{'([^']+)'\})"); $srcNames[$(if ($sn.Success) { $sn.Groups[1].Value + $sn.Groups[2].Value } else { "$($f.Rel)@$($m.Index)" })] = $true
            $attr = Resolve-TemplateLabel $attr $f.Root
            # the label is `label="x"`, `label={'x'}`, a two-way choice `label={cond ? 'A' : 'B'}` (shown as "A / B") or, for a radio or checkbox group, `legend="x"`
            $lm = [regex]::Match($attr, "\b(?:label|legend)=(?:""([^""]+)""|\{'([^']+)'\}|\{""([^""]+)""\}|\{[^{}`$]*?\?\s*'([^'`$]+)'\s*:\s*'([^'`$]+)'\s*\})")
            if (-not $lm.Success) {
                if ($attr -match '\blabel=\{\s*(\w+)\.label\s*\}') {
                    # fields built from a table of `{ name: 'x', label: 'Y' }` entries of the same file (a map over the table renders them)
                    foreach ($te in [regex]::Matches($f.Text, "\{\s*name:\s*'([\w.]+)',\s*label:\s*'([^'`$]+)'([^{}]*?)\}")) {
                        $tcode = $te.Groups[1].Value; if ($seen.ContainsKey($tcode)) { continue }; $seen[$tcode] = $true
                        $fields.Add([ordered]@{ code = $tcode; labelEn = $te.Groups[2].Value; labelEs = ''; type = $(if ($te.Groups[3].Value -match 'date:\s*true') { 'Date' } else { 'Text' }); required = [bool]($te.Groups[3].Value -match 'required:\s*true'); maxLength = $null; pattern = $null; sensitivity = (Get-FieldSensitivity $te.Groups[2].Value $tcode); sortOrder = $fields.Count + 1; zod = $false })
                    }
                }
                elseif ($attr -match '\b(?:label|legend)=') { $dynamic++ }
                continue
            }
            $label = ($lm.Groups[1].Value + $lm.Groups[2].Value + $lm.Groups[3].Value)
            if ($lm.Groups[4].Success) { $label = $lm.Groups[4].Value + ' / ' + $lm.Groups[5].Value }
            $nm = [regex]::Match($attr, "\b(?:name|name1)=(?:""([^""]+)""|\{'([^']+)'\})")
            $name = if ($nm.Success) { $nm.Groups[1].Value + $nm.Groups[2].Value } else { '' }
            $code = if ($name) { $name } else { ConvertTo-Slug $label }
            if ($seen.ContainsKey($code)) { continue }
            $seen[$code] = $true
            $req = ($attr -match '(?<![\w=.-])required(?=\s|/|$)') -or ($attr -match '\brequired=\{true\}') -or ($attr -match '\brequired=\{\s*!\s*isEdit\s*\}')
            $conditional = (-not $req) -and ($attr -match '\brequired=\{(?!\s*false\s*\})')
            $max = $null
            $mm = [regex]::Match($attr, 'maxLength=\{\s*([A-Za-z0-9_.]+)\s*\}')
            if ($mm.Success) {
                if ($mm.Groups[1].Value -match '^\d+$') { $max = [int]$mm.Groups[1].Value }
                elseif ($Index.Limits.ContainsKey($mm.Groups[1].Value)) { $max = $Index.Limits[$mm.Groups[1].Value] }
                else { $unresolved++ }
            }
            $type = $script:ControlTypes[$ctl]; $pattern = $null
            if ($ctl -eq 'FormTextField') {
                $tm = [regex]::Match($attr, '\btype="(\w+)"')
                if ($tm.Success) { $type = switch ($tm.Groups[1].Value) { 'text' { $type } 'tel' { 'Phone' } 'datetime-local' { 'DateTime' } default { (Get-Culture).TextInfo.ToTitleCase($tm.Groups[1].Value) } } }
                if ($attr -match 'inputFormat="phone"') { $type = 'Phone' }
            }
            if ($ctl -eq 'FormFileDropzone') {
                $sz = [regex]::Match($attr, 'maxSizeMb=\{\s*([A-Za-z0-9_.]+)\s*\}'); $mb = $null
                if ($sz.Success) { if ($sz.Groups[1].Value -match '^\d+$') { $mb = [int]$sz.Groups[1].Value } elseif ($Index.Limits.ContainsKey($sz.Groups[1].Value)) { $mb = $Index.Limits[$sz.Groups[1].Value] } }
                if ($null -ne $mb) { $pattern = "max $mb MB" }
            }
            $om = [regex]::Match($attr, '\boptions=\{\s*([A-Z][A-Z0-9_]+)\s*\}')
            if ($om.Success -and $StaticOptions.ContainsKey($om.Groups[1].Value)) { $pattern = 'one of: ' + ($StaticOptions[$om.Groups[1].Value] -join ', ') }
            $zr = $null
            foreach ($k in @($name, ($name -split '\.')[-1])) { if ($k -and $zod.ContainsKey($k)) { $zr = $zod[$k]; break } }
            $source = if ($req) { 'attr' } else { '' }
            if ($zr) {
                if ($zr.required -and -not $req) { $req = $true; $source = 'zod' }
                if ($null -eq $max -and $null -ne $zr.max) { $max = $zr.max }
                if (-not $pattern -and $zr.pattern) { $pattern = $zr.pattern }
            }
            if ($conditional -and -not $req -and -not $pattern) { $pattern = 'required in some cases' }
            $fields.Add([ordered]@{ code = $code; labelEn = $label; labelEs = ''; type = $type; required = [bool]$req; maxLength = $max; pattern = $pattern; sensitivity = (Get-FieldSensitivity $label $name); sortOrder = $fields.Count + 1; zod = [bool]$zr })
        }
        if ($f.Text -match 'ButtonNavbar|<Tabs\b') {
            foreach ($t in [regex]::Matches($f.Text, "\bkey:\s*'[\w-]+'(?:\s+as\s+const)?,(?:[^{}]*?)\blabel:\s*'([^'$]+)'")) { $tl = $t.Groups[1].Value; if (-not $tabs.Contains($tl)) { $tabs.Add($tl) } }
        }
        if ($f.Rel -match '/pages/') {
            if ($f.Text -match '<DataTable\b') {
                foreach ($c in [regex]::Matches($f.Text, "\bheader:\s*'([^']+)'")) { if (-not $columns.Contains($c.Groups[1].Value)) { $columns.Add($c.Groups[1].Value) } }
                foreach ($c in [regex]::Matches($f.Text, '<(?:Select|InputField|DateRangeField|SearchField|CommonSwitch)\b')) { $fa = Get-JsxAttributeText $f.Text ($c.Index + $c.Length); if ($fa) { $fl = [regex]::Match($fa, '\blabel="([^"]+)"'); if ($fl.Success -and -not $filters.Contains($fl.Groups[1].Value)) { $filters.Add($fl.Groups[1].Value) } } }
            }
        }
    }
    $ui = Get-PageUi $Index $Files $Consts $Arrays $Route
    # a `key`/`label` pair that is a row-menu item (it has an onSelect) is not a tab
    $itemLabels = @($ui.RowItems | ForEach-Object { $_.Label }) + @($ui.Buttons | ForEach-Object { $_.Label })
    $tabs = @($tabs | Where-Object { $itemLabels -notcontains $_ })
    return [pscustomobject]@{ Fields = $fields.ToArray(); Tabs = $tabs; Columns = $columns.ToArray(); Filters = $filters.ToArray(); Buttons = @($ui.Buttons | ForEach-Object { $_.Label }); RowMenu = @($ui.RowItems | ForEach-Object { $_.Label }); Ui = $ui; SourceButtons = [regex]::Matches($allText, '<Button\b').Count; SourceControlNames = $srcNames.Count; SourceControls = @([regex]::Matches($allText, '<(Form[A-Za-z]+)(?=[\s/>])') | Where-Object { $script:ControlTypes.ContainsKey($_.Groups[1].Value) }).Count; DynamicLabels = $dynamic; UnresolvedLimits = $unresolved
                              UsesLocationState = [bool]($allText -match 'useLocation\(\)' -and $allText -match 'location\.state|state\??\.\w+|as \{ id') }
}

# Static option lists: CONSTANT -> the labels of `{ value: .., label: '..' }` items, from the module files (an array constant, possibly in Object.freeze).
function Get-StaticOptionIndex($Index) {
    $map = @{}
    foreach ($f in $Index.Files) {
        foreach ($m in [regex]::Matches($f.Text, '(?s)(?:export\s+)?const\s+([A-Z][A-Z0-9_]+)\s*=\s*(?:Object\.freeze\()?\[(.{0,1500}?)\]\s*(?:as\s+const)?\)?\s*(?:\r?\n|;)')) {
            $labels = @([regex]::Matches($m.Groups[2].Value, "label:\s*'([^'$]+)'") | ForEach-Object { $_.Groups[1].Value })
            if ($labels.Count -gt 0 -and $labels.Count -le 8 -and -not $map.ContainsKey($m.Groups[1].Value)) { $map[$m.Groups[1].Value] = $labels }
        }
    }
    return $map
}

# ---- what the page offers the user: menu path, buttons, row actions, where each leads -----------------------------------------------------------------------------------------

# Route constants of the frontend modules: 'NAME.key' (a frozen object of paths) and 'NAME' (a string constant) -> the route. A name defined in the module root of the reader wins ("root|NAME.key"); a name
# defined with two different values in different modules is ambiguous and resolves to nothing.
function Get-ConstantIndex($Index) {
    $map = @{}
    $put = {
        param($root, $name, $value)
        $map["$root|$name"] = $value
        if (-not $map.ContainsKey($name)) { $map[$name] = $value } elseif ($map[$name] -ne $value) { $map[$name] = '' }
    }
    foreach ($f in $Index.Files) {
        foreach ($m in [regex]::Matches($f.Text, '(?s)\b([A-Z][A-Z0-9_]+)\s*(?::[^=\r\n]+)?=\s*(?:Object\.freeze\()?\{([^{}]*)\}')) {
            foreach ($kv in [regex]::Matches($m.Groups[2].Value, "(\w+)\s*:\s*'(/[^']*)'")) { & $put $f.Root ($m.Groups[1].Value + '.' + $kv.Groups[1].Value) $kv.Groups[2].Value }
        }
        foreach ($m in [regex]::Matches($f.Text, "(?m)\b([A-Z][A-Z0-9_]+)\s*(?::\s*string)?\s*=\s*'(/[^']*)'")) { & $put $f.Root $m.Groups[1].Value $m.Groups[2].Value }
    }
    return $map
}

# NAME -> the string items of a constant array (`const X_STEPS = Object.freeze(['A', 'B'] as const)`), for the steps of a wizard.
function Get-StringArrayIndex($Index) {
    $map = @{}
    foreach ($f in $Index.Files) {
        foreach ($m in [regex]::Matches($f.Text, "(?s)\b([A-Z][A-Z0-9_]+)\s*(?::[^=\r\n]+)?=\s*(?:Object\.freeze\()?\[\s*((?:'[^'\r\n]*'\s*,?\s*)+)\]")) {
            $items = @([regex]::Matches($m.Groups[2].Value, "'([^'\r\n]*)'") | ForEach-Object { $_.Groups[1].Value })
            if ($items.Count -gt 0 -and -not $map.ContainsKey($m.Groups[1].Value)) { $map[$m.Groups[1].Value] = $items }
        }
    }
    return $map
}

# The route an expression names: a literal '/x', a constant NAME or NAME.key, else $null.
function Resolve-NavExpr([string]$Expr, [string]$Root, $Consts) {
    $e = $Expr.Trim().Replace('?.', '.')
    $lm = [regex]::Match($e, "^['""``](/[^'""``$]*)['""``]$")
    if ($lm.Success) { return $lm.Groups[1].Value }
    if ($e -match '^[A-Za-z_][\w.]*$') { foreach ($k in @("$Root|$e", $e)) { if ($Consts.ContainsKey($k) -and $Consts[$k]) { return [string]$Consts[$k] } } }
    return $null
}

# The value of a property of the object that holds a route in a kind table (`{ listPath: '/religious-men', addLabel: 'Add Religious Man', ... }` or the `paths: { list: '/councils' }` block of a kind): the
# nearest enclosing brace blocks of every place the route is written, up to three levels. Used where a page takes its label or target from `kind.addLabel` or `config.addPath`.
function Get-KindProp([string[]]$Names, [string]$Root) {
    $route = $script:NavRoute; if (-not $route -or -not $script:NavIndex) { return $null }
    $rx = [regex]("\b(?:" + (($Names | ForEach-Object { [regex]::Escape($_) }) -join '|') + ")\s*:\s*'([^']+)'")
    $q = "'" + $route + "'"
    foreach ($f in $script:NavIndex.Files) {
        if ($f.Root -ne $Root -or $f.Text.IndexOf($q) -lt 0) { continue }
        $pos = 0
        while (($i = $f.Text.IndexOf($q, $pos)) -ge 0) {
            $pos = $i + 1; $open = $i
            for ($level = 0; $level -lt 3; $level++) {
                $depth = 0; $j = $open - 1
                while ($j -ge 0 -and $open - $j -lt 3000) { $c = $f.Text[$j]; if ($c -eq '}') { $depth++ } elseif ($c -eq '{') { if ($depth -eq 0) { break }; $depth-- }; $j-- }
                if ($j -lt 0 -or $open - $j -ge 3000) { break }
                $depth = 0; $k = $j
                while ($k -lt $f.Text.Length -and $k - $j -lt 3000) { $c = $f.Text[$k]; if ($c -eq '{') { $depth++ } elseif ($c -eq '}') { $depth--; if ($depth -eq 0) { break } }; $k++ }
                $m = $rx.Match($f.Text.Substring($j, [math]::Min($k - $j + 1, $f.Text.Length - $j)))
                if ($m.Success) { return $m.Groups[1].Value }
                $open = $j
            }
        }
    }
    return $null
}

# The property names a path expression such as `config.addPath` or `kind.paths.add` may be written under in a kind table.
function Get-KindPathNames([string]$Expr) {
    $seg = ($Expr.Replace('?.', '.') -split '\.')[-1]
    switch ($seg) { 'addPath' { return @('addPath', 'add') } 'editPath' { return @('editPath', 'edit') } 'menuPath' { return @('menuPath', 'listPath', 'list') } 'listPath' { return @('listPath', 'list') } 'detailPath' { return @('detailPath') } 'importPath' { return @('importPath', 'import') } default { return @($seg) } }
}
# A label written as a template of a kind table value (`label={`${kind.label} Name`}`) becomes a literal label when the table holds the value.
function Resolve-TemplateLabel([string]$Attr, [string]$Root) {
    $m = [regex]::Match($Attr, '\blabel=\{`([^`$]*)\$\{[\w?.]+\.(\w+)\}([^`$]*)`\}')
    if (-not $m.Success) { return $Attr }
    $v = Get-KindProp @($m.Groups[2].Value) $Root
    if (-not $v) { return $Attr }
    return $Attr.Replace($m.Value, 'label="' + $m.Groups[1].Value + $v + $m.Groups[3].Value + '"')
}
# Where a click leads: the first navigate(...) or window.open(...) of the snippet, else (one or two levels) of the handler function the snippet calls. Returns the route, '' for a navigate whose target
# depends on the record (a variable), or $null when the snippet does not navigate.
function Get-NavTarget([string]$Snippet, [string]$FileText, [string]$Root, $Consts, [int]$Depth = 0) {
    $m = [regex]::Match($Snippet, "(?:navigate|window\.open)\(\s*('/[^']*'|""/[^""]*""|``/[^``]*``|[A-Za-z_][\w.?]*)")
    if ($m.Success) {
        $t = Resolve-NavExpr $m.Groups[1].Value $Root $Consts; if ($t) { return $t }
        if ($m.Groups[1].Value -match '^[A-Za-z_][\w.?]*$') { $k = Get-KindProp (Get-KindPathNames $m.Groups[1].Value) $Root; if ($k -and $k.StartsWith('/')) { return $k } }
        return ''
    }
    if ($Depth -ge 2) { return $null }
    $skip = 'void', 'navigate', 'e', 'event', 'row', 'item', 'set', 'true', 'false', 'null', 'undefined', 'async', 'await', 'return', 'if', 'else'
    foreach ($c in [regex]::Matches($Snippet, '\b([a-z]\w*)\b(?=\s*(?:\(|\}|\)|,|$))')) {
        $name = $c.Groups[1].Value
        if ($skip -contains $name -or $name -match '^set[A-Z]') { continue }
        $d = [regex]::Match($FileText, "(?:const|function)\s+$([regex]::Escape($name))\b")
        if (-not $d.Success) { continue }
        $body = $FileText.Substring($d.Index, [math]::Min(900, $FileText.Length - $d.Index))
        $cut = [regex]::Match($body.Substring(20), '\r?\n\s{0,4}(?:const|function|export)\s')
        if ($cut.Success) { $body = $body.Substring(0, 20 + $cut.Index) }
        $r = Get-NavTarget $body $FileText $Root $Consts ($Depth + 1)
        if ($null -ne $r) { return $r }
    }
    return $null
}

# Whether a control only shows in the edit form ('edit') or only in the add form ('add'): the nearest enclosing `<Show when={isEdit ...}>` or `isEdit &&` test before it, else ''.
function Get-ModeGate([string]$Text, [int]$Pos) {
    $start = [math]::Max(0, $Pos - 700)
    $pre = $Text.Substring($start, $Pos - $start)
    $ms = [regex]::Matches($pre, '<Show\s+when=\{([^}]*)\}|\{\s*([!\w.&\s]*?)\s*&&\s*\(?\s*$')
    if ($ms.Count -eq 0) { return '' }
    $last = $ms[$ms.Count - 1]
    if ($pre.Substring($last.Index) -match '</Show>') { return '' }
    $cond = $last.Groups[1].Value + $last.Groups[2].Value
    if ($cond -match '!\s*isEdit\b' -or $cond -match '\bisAdd\b|\bisNew\b|\bisCreate\b') { return 'add' }
    if ($cond -match '\bisEdit\b') { return 'edit' }
    return ''
}
# Whether a control sits in a branch that only a user with the Write right sees: 'W' (a canWrite branch), 'R' (the read-only else branch of such a test) or '' (no test found just before it).
function Get-RightGate([string]$Text, [int]$Pos, [bool]$ReadBranch = $false) {
    $start = [math]::Max(0, $Pos - 900)
    $pre = $Text.Substring($start, $Pos - $start)
    $ms = [regex]::Matches($pre, '\b(?:access|\w*[aA]ccess)\.can(?:Write|Edit|Add|Create|Delete|Manage)\b\s*(?:\?|&&|\))|when=\{[^}]*\bcan(?:Write|Edit|Add|Create|Delete|Manage)\b|\bcanWrite\s*(?:\?|&&)')
    if ($ms.Count -eq 0) { return '' }
    $tail = $pre.Substring($ms[$ms.Count - 1].Index)
    if ($tail -match '</Show>' -or $tail -match '\)\s*:\s*undefined' -or $tail -match ':\s*null\b') { return '' }
    if ($ReadBranch -and $tail -match '\]\s*:\s*\[') { return 'R' }
    if ($tail -match '\)\s*:\s*\(' -or $tail -match '\]\s*:\s*\[') { return '' }
    return 'W'
}

# The text of a button child ("Add Vicariate", "{isEdit ? 'Save Changes' : 'Add'}") as a label, or $null when it has no fixed words.
function Get-ChildLabel([string]$Child) {
    $c = ([regex]::Replace($Child, '<[A-Za-z][^<>]*/>', '') -replace '<[^>]+>', ' ').Trim()
    $m = [regex]::Match($c, '^([A-Z0-9][^<>{}$`]*?)\s*$')
    if ($m.Success) { return ($m.Groups[1].Value -replace '\s{2,}', ' ') }
    $m = [regex]::Match($c, "^\{\s*(?:[^'{}]*\?\s*)?'([^'$]+)'\s*(?::\s*'([^'$]+)')?\s*\}$")
    if ($m.Success) { if ($m.Groups[2].Success) { return $m.Groups[1].Value + ' / ' + $m.Groups[2].Value } else { return $m.Groups[1].Value } }
    return $null
}

# Buttons, links, row-menu items, row click, sections, wizard steps and table tools of a page, read from the page files and the components they import. Every item keeps its label, the route it leads to
# when the code names it (a navigate call or a `to` prop, constants and one level of handler functions followed), and the right it needs when it sits in a canWrite branch.
function Get-PageUi($Index, $Files, $Consts, $Arrays, [string]$Route) {
    $script:NavIndex = $Index; $script:NavRoute = $Route
    $buttons = New-Object System.Collections.Generic.List[object]; $rowItems = New-Object System.Collections.Generic.List[object]; $sections = New-Object System.Collections.Generic.List[string]
    $steps = @(); $rowClick = $null; $export = $false; $search = $true; $selectable = $false; $hasConfirm = $false; $bulk = $false
    $generic = '^(Cancel|Close|No|Yes|OK|Retry|Clear|Reset|Apply|Search|Continue|Previous|Next|Done|Dismiss|Try Again|Refresh|Reload|Remove)$'
    # a component used only inside an edit-only (or add-only) region of the file that renders it inherits that mode
    $modeOfFile = @{}
    foreach ($g in $Files) {
        foreach ($nm in [regex]::Matches($g.Text, 'export\s+(?:default\s+)?(?:function|const)\s+([A-Z]\w+)')) {
            $cn = $nm.Groups[1].Value
            foreach ($f2 in $Files) { if ($f2.Rel -eq $g.Rel) { continue }; $um = [regex]::Match($f2.Text, "<$cn\b"); if ($um.Success) { $md = Get-ModeGate $f2.Text $um.Index; if ($md -and -not $modeOfFile.ContainsKey($g.Rel)) { $modeOfFile[$g.Rel] = $md } } }
        }
    }
    foreach ($f in ($Files | Where-Object { $_.Rel -match '\.tsx$' })) {
        $t = $f.Text; $root = $f.Root; $inheritMode = $(if ($modeOfFile.ContainsKey($f.Rel)) { $modeOfFile[$f.Rel] } else { '' })
        if ($t -match '<ConfirmDialog\b') { $hasConfirm = $true }
        # buttons and links
        foreach ($m in [regex]::Matches($t, '<(Button|IconButton|RowButton|CardLink|TextLink)\b')) {
            $tag = $m.Groups[1].Value
            $attr = Get-JsxAttributeText $t ($m.Index + $m.Length); if ($null -eq $attr) { continue }
            $label = $null
            $lm = [regex]::Match($attr, "\b(?:label|aria-label)=(?:""([^""]+)""|\{'([^']+)'\})")
            if ($tag -in 'IconButton', 'RowButton') { if ($lm.Success) { $label = $lm.Groups[1].Value + $lm.Groups[2].Value } }
            elseif (-not $attr.TrimEnd().EndsWith('/')) {
                $from = $m.Index + $m.Length + $attr.Length + 1
                if ($from -lt $t.Length) { $rest = $t.Substring($from, [math]::Min(400, $t.Length - $from)); $e = $rest.IndexOf("</$tag>"); if ($e -ge 0) { $label = Get-ChildLabel $rest.Substring(0, $e) } }
            }
            if (-not $label -and $tag -notin 'IconButton', 'RowButton' -and -not $attr.TrimEnd().EndsWith('/')) {
                # a label taken from a kind table: `{kind.addLabel}`
                $from2 = $m.Index + $m.Length + $attr.Length + 1
                if ($from2 -lt $t.Length) { $rest2 = $t.Substring($from2, [math]::Min(200, $t.Length - $from2)); $e2 = $rest2.IndexOf("</$tag>"); if ($e2 -ge 0) { $km = [regex]::Match($rest2.Substring(0, $e2), '^\s*\{\s*[\w?.]+\.(\w*[Ll]abel|\w*Title)\s*\}\s*$'); if ($km.Success) { $label = Get-KindProp @($km.Groups[1].Value) $root } else { $tk = [regex]::Match($rest2.Substring(0, $e2), '^\s*\{\s*`([^`$]*)\$\{[\w?.]+\.(\w+)\}([^`$]*)`\s*\}\s*$'); if ($tk.Success) { $tv = Get-KindProp @($tk.Groups[2].Value) $root; if ($tv) { $label = $tk.Groups[1].Value + $tv + $tk.Groups[3].Value } } } } }
            }
            if (-not $label -or $label -match $generic) { continue }
            $target = $null
            $tm = [regex]::Match($attr, "\bto=(?:""(/[^""]*)""|\{([^}]+)\})")
            if ($tm.Success) { $target = if ($tm.Groups[1].Success) { $tm.Groups[1].Value } else { $x = Resolve-NavExpr $tm.Groups[2].Value $root $Consts; if ($x) { $x } else { '' } } }
            else {
                $oc = $attr.IndexOf('onClick=')
                if ($oc -ge 0) { $target = Get-NavTarget $attr.Substring($oc, [math]::Min(500, $attr.Length - $oc)) $t $root $Consts }
            }
            $kind = if ($tag -in 'CardLink', 'TextLink') { 'link' } else { 'button' }
            $submit = $attr -match '\btype="submit"'
            $buttons.Add([pscustomobject]@{ Kind = $kind; Label = $label; Target = $target; Right = (Get-RightGate $t $m.Index); Mode = $(if ($x = (Get-ModeGate $t $m.Index)) { $x } else { $inheritMode }); Submit = [bool]$submit })
        }
        # row-menu items: `label: '..'` followed by an onSelect in the same object
        foreach ($m in [regex]::Matches($t, "\blabel:\s*'([^'`$]+)'")) {
            $after = $t.Substring($m.Index + $m.Length, [math]::Min(700, $t.Length - $m.Index - $m.Length))
            # the rest of the object the label belongs to: up to the brace that closes it
            $depth = 1; $endAt = $after.Length
            for ($ci = 0; $ci -lt $after.Length; $ci++) { $ch = $after[$ci]; if ($ch -eq '{') { $depth++ } elseif ($ch -eq '}') { $depth--; if ($depth -eq 0) { $endAt = $ci; break } } }
            $seg = $after.Substring(0, $endAt)
            if ($seg -notmatch '\bonSelect:') { continue }
            $label = $m.Groups[1].Value
            $target = Get-NavTarget $seg $t $root $Consts
            $danger = $seg -match "tone:\s*'danger'"
            $rowItems.Add([pscustomobject]@{ Label = $label; Target = $target; Right = (Get-RightGate $t $m.Index $true); Danger = [bool]$danger })
        }
        foreach ($m in [regex]::Matches($t, '<PrintableDocument\b')) { $pa = Get-JsxAttributeText $t ($m.Index + $m.Length); if ($pa -and $pa -match '\bprintButtonId=') { $buttons.Add([pscustomobject]@{ Kind = 'button'; Label = 'Print'; Target = $null; Right = ''; Mode = ''; Submit = $false }) } }
        $rc = [regex]::Match($t, '\bonRowClick=\{')
        if ($rc.Success -and $null -eq $rowClick) { $x = Get-NavTarget $t.Substring($rc.Index, [math]::Min(400, $t.Length - $rc.Index)) $t $root $Consts; if ($null -ne $x) { $rowClick = $x } }
        foreach ($m in [regex]::Matches($t, '<FormSection\b')) {
            $attr = Get-JsxAttributeText $t ($m.Index + $m.Length); if ($null -eq $attr) { continue }
            $tm = [regex]::Match($attr, "\btitle=(?:""([^""]+)""|\{'([^']+)'\})")
            if ($tm.Success) { $s = $tm.Groups[1].Value + $tm.Groups[2].Value; if (-not $sections.Contains($s) -and -not $sections.Contains("$s (edit only)")) { $sections.Add($(if ((Get-ModeGate $t $m.Index) -eq 'edit') { "$s (edit only)" } else { $s })) } }
        }
        $sm = [regex]::Match($t, '<Stepper\b[^>]*?\bsteps=\{\[?\.{0,3}([A-Z][A-Z0-9_]+)\]?\}')
        if ($sm.Success -and $steps.Count -eq 0 -and $Arrays.ContainsKey($sm.Groups[1].Value)) { $steps = @($Arrays[$sm.Groups[1].Value]) }
        foreach ($m in [regex]::Matches($t, '<DataTable\b')) {
            $attr = Get-JsxAttributeText $t ($m.Index + $m.Length); if ($null -eq $attr) { continue }
            if ($attr -match '\bexportFileName=') { $export = $true }
            if ($attr -match '\bsearchable=\{false\}') { $search = $false }
            if ($attr -match '\bselectable\b') { $selectable = $true }
            if ($attr -match '\bbulkActions=') { $bulk = $true }
        }
    }
    # dedupe in order of appearance
    $b2 = New-Object System.Collections.Generic.List[object]; $seen = @{}
    foreach ($b in $buttons) { $k = "$($b.Kind)|$($b.Label)|$($b.Target)"; if (-not $seen.ContainsKey($k)) { $seen[$k] = $true; $b2.Add($b) } }
    $r2 = New-Object System.Collections.Generic.List[object]; $seen = @{}
    foreach ($b in $rowItems) { $k = "$($b.Label)|$($b.Target)|$($b.Right)"; if (-not $seen.ContainsKey($k)) { $seen[$k] = $true; $r2.Add($b) } }
    return [pscustomobject]@{ Buttons = $b2.ToArray(); RowItems = $r2.ToArray(); RowClick = $rowClick; Sections = $sections.ToArray(); Steps = $steps; Export = $export; Search = $search; Selectable = $selectable; Bulk = $bulk; HasConfirm = $hasConfirm }
}

# Merges the FluentValidation rules of the page's endpoint body DTOs into its fields (the API is authoritative): a required or longer limit it states is taken, a difference with the form is counted.
# $Rules is the merged (property -> rule) of those DTOs; $Stats gets the counts for the coverage report.
function Merge-BackendRules($Fields, $Rules, $Stats) {
    foreach ($fd in $Fields) {
        $name = ($fd.code -split '\.')[-1]; $rule = $null
        foreach ($kv in $Rules.GetEnumerator()) { if ([string]::Equals($kv.Key, $name, [System.StringComparison]::OrdinalIgnoreCase)) { $rule = $kv.Value; break } }
        if ($null -eq $rule) {
            if ($fd.type -ne 'File') { $Stats.NoBackendRule++ }
            continue
        }
        $Stats.Matched++
        if ($rule.required -and -not $fd.required -and $fd.type -notin 'MultiSelect', 'Tags', 'Boolean', 'File') { $fd.required = $true; $Stats.RequiredFromApi++; $Stats.Notes.Add("$($fd.code): optional in the form, required by the API") }
        elseif ($fd.required -and -not $rule.required -and -not $rule.conditional) { $Stats.RequiredOnlyInForm++ }
        if ($null -ne $rule.max) {
            if ($null -eq $fd.maxLength) { $fd.maxLength = $rule.max; $Stats.MaxFromApi++ }
            elseif ($fd.maxLength -ne $rule.max) { $Stats.Notes.Add("$($fd.code): maximum length $($fd.maxLength) in the form, $($rule.max) in the API (the smaller is kept)"); $fd.maxLength = [math]::Min([int]$fd.maxLength, [int]$rule.max); $Stats.MaxDiffers++ }
        }
        if (-not $fd.pattern) { if ($rule.email) { $fd.pattern = 'email' } elseif ($rule.range) { $fd.pattern = "number $($rule.range)" } }
        $fd['api'] = $true
    }
}

# ---- the words of the derived text (English here; the Spanish of each key is in curation/labels-es.json, section uiEs) -------------------------------------------------------------

$script:UiEn = @{
    menu = 'Menu'; mainMenu = 'Main Menu'; notMenuItem = 'not a menu item'; openFrom = 'Open it from {0}'; with = 'with'; button = 'the {0} button'; link = 'the {0} link'; rowAction = 'the {0} row action'
    rowClick = 'a click on a row'; or = 'or'; belongsTo = 'It belongs to {0}'; gridRowMenu = 'Embedded grid row menu'; clickGridRow = 'Clicking a row of the grid opens'; embeddedGrid = 'Embedded grid columns'; editOnly = 'edit form only'; needsRecord = 'It needs the record chosen in the list.'; buttons = 'Buttons'; rowMenu = 'Row menu'
    clickRow = 'Clicking a row opens'; tabs = 'Tabs'; sections = 'Sections'; steps = 'Steps'; filters = 'Filters'; table = 'Table'; columns = 'Columns'; write = '[Write]'; readOnly = '[Read only]'
    confirm = 'asks to confirm'; tableTools = 'search, print, export to Excel or Word'; tableSearch = 'search'; reachedFrom = 'Reached from'
}

function Get-UiWord($Dict, [string]$Key, [bool]$Es) {
    if ($Es -and $Dict.ContainsKey($Key) -and $Dict[$Key]) { return [string]$Dict[$Key] }
    return [string]$script:UiEn[$Key]
}

# One button, link or row-menu item as text: label, [Write] or [Read only] when it sits in a Write or read-only branch, "asks to confirm" for a delete that opens a confirmation, then -> the route it leads to.
function Format-UiItem($Item, [bool]$Es, $Dict, $LabelsEs, [bool]$Confirm) {
    $label = [string]$Item.Label
    if ($Es -and $LabelsEs.ContainsKey($label)) { $label = [string]$LabelsEs[$label] }
    $text = $label
    if ($Item.Right -eq 'W') { $text += ' ' + (Get-UiWord $Dict 'write' $Es) } elseif ($Item.Right -eq 'R') { $text += ' ' + (Get-UiWord $Dict 'readOnly' $Es) }
    $isDanger = ($Item.PSObject.Properties['Danger'] -and $Item.Danger) -or ([string]$Item.Label -match '^(Delete|Remove|Deactivate|Archive|Void|Discard|Cancel Registration)')
    if ($Confirm -and $isDanger -and -not $Item.Target) { $text += ' (' + (Get-UiWord $Dict 'confirm' $Es) + ')' }
    if ($Item.Target) { $text += ' -> ' + $Item.Target }
    return $text
}

# "Label: item; item." with whole items only, at most $Max characters; $null when there is nothing to say. The separator is "; " for items that carry a route and ", " for plain names.
function Join-UiItems([string]$Label, $Items, [int]$Max, [string]$Sep = '; ') {
    $list = @($Items | Where-Object { $_ }); if ($list.Count -eq 0) { return $null }
    $text = "${Label}: "; $n = 0
    foreach ($i in $list) { $add = $(if ($n -gt 0) { $Sep } else { '' }) + $i; if (($text + $add).Length + 1 -gt $Max) { break }; $text += $add; $n++ }
    if ($n -eq 0) { return $null }
    $omitted = $list.Count - $n
    return $text + $(if ($omitted -gt 0) { " (+$omitted more)" } else { '' }) + '.'
}

# The derived text of a page, in priority order and within $Budget characters: menu line, buttons, row menu, tabs, steps, sections, filters, table tools, columns. A segment that does not fit whole is cut at an
# item. $Mode is 'add' or 'edit' for the two forms that share one page file: what only the other mode shows is left out. A form page has no table of its own: a grid it holds is called an embedded grid.
function Get-UiTail($Content, [string]$MenuLine, [bool]$Es, $Dict, $LabelsEs, [int]$Budget, [string]$Mode = '') {
    $segments = New-Object System.Collections.Generic.List[string]
    if ($MenuLine) { $segments.Add($MenuLine) }
    if ($Content) {
        $ui = $Content.Ui; $conf = [bool]$ui.HasConfirm
        $tr = { param($x) $x = [string]$x; if ($Es -and $LabelsEs.ContainsKey($x)) { [string]$LabelsEs[$x] } else { $x } }
        $isForm = ($Mode -ne '' -or ($Content.Fields.Count -gt 0 -and $Content.Columns.Count -eq 0))
        $btn = @($ui.Buttons | Where-Object { -not ($Mode -eq 'add' -and $_.Mode -eq 'edit') -and -not ($Mode -eq 'edit' -and $_.Mode -eq 'add') } | ForEach-Object { Format-UiItem $_ $Es $Dict $LabelsEs $conf })
        $s = Join-UiItems (Get-UiWord $Dict 'buttons' $Es) $btn 330; if ($s) { $segments.Add($s) }
        $row = @($ui.RowItems | ForEach-Object { Format-UiItem $_ $Es $Dict $LabelsEs $conf })
        $rowSeg = Join-UiItems (Get-UiWord $Dict $(if ($isForm) { 'gridRowMenu' } else { 'rowMenu' }) $Es) $row 330
        if ($null -ne $ui.RowClick -and $ui.RowClick -ne '') { $rowSeg = $(if ($rowSeg) { $rowSeg + ' ' } else { '' }) + (Get-UiWord $Dict $(if ($isForm) { 'clickGridRow' } else { 'clickRow' }) $Es) + ' ' + $ui.RowClick + '.' }
        if ($Content.Columns.Count -gt 0 -and $isForm) { $cols = Join-UiItems (Get-UiWord $Dict 'embeddedGrid' $Es) @($Content.Columns | ForEach-Object { & $tr $_ }) 110 ', '; $rowSeg = (@($cols, $rowSeg) | Where-Object { $_ }) -join ' ' }
        if ($rowSeg -and -not ($Mode -eq 'add' -and $isForm -and $ui.Sections -match '\(edit only\)')) { $segments.Add($rowSeg) }
        $s = Join-UiItems (Get-UiWord $Dict 'tabs' $Es) @($Content.Tabs | ForEach-Object { & $tr $_ }) 160 ', '; if ($s) { $segments.Add($s) }
        $s = Join-UiItems (Get-UiWord $Dict 'steps' $Es) @($ui.Steps | ForEach-Object { & $tr $_ }) 140 ', '; if ($s) { $segments.Add($s) }
        $s = Join-UiItems (Get-UiWord $Dict 'sections' $Es) @($ui.Sections | ForEach-Object { $x = [string]$_; if ($x.EndsWith(' (edit only)')) { (& $tr $x.Substring(0, $x.Length - 12)) + ' (' + (Get-UiWord $Dict 'editOnly' $Es) + ')' } else { & $tr $x } }) 170 ', '; if ($s) { $segments.Add($s) }
        $s = Join-UiItems (Get-UiWord $Dict 'filters' $Es) @($Content.Filters | ForEach-Object { & $tr $_ }) 130 ', '; if ($s) { $segments.Add($s) }
        if (-not $isForm -and ($Content.Columns.Count -gt 0 -or $ui.Export)) {
            $tools = if ($ui.Export) { Get-UiWord $Dict 'tableTools' $Es } elseif ($ui.Search) { Get-UiWord $Dict 'tableSearch' $Es } else { $null }
            if ($tools) { $segments.Add((Get-UiWord $Dict 'table' $Es) + ': ' + $tools + '.') }
        }
        if (-not $isForm) { $s = Join-UiItems (Get-UiWord $Dict 'columns' $Es) @($Content.Columns | ForEach-Object { & $tr $_ }) 200 ', '; if ($s) { $segments.Add($s) } }
    }
    $out = ''
    foreach ($seg in $segments) {
        $room = $Budget - $out.Length - 1
        if ($seg.Length -le $room) { $out += $(if ($out) { ' ' } else { '' }) + $seg; continue }
        if ($room -ge 70) {
            # cut the segment at its last item that fits
            $cut = $seg.Substring(0, $room); $i = [math]::Max($cut.LastIndexOf('; '), $cut.LastIndexOf(', '))
            if ($i -gt 20) { $out += $(if ($out) { ' ' } else { '' }) + $cut.Substring(0, $i).TrimEnd(' ', ';', ',') + '.' }
        }
    }
    return $out
}

# ==== curation: the texts the code cannot give ===================================================================================================================================

# scripts/ai-knowledge/curation/{portal}.json: committed, human wording keyed by menu route (pages), by module code (modules) and by sub-page kind (templates). Returns hashtables; a missing file is empty.
function Read-Curation([string]$Path) {
    $out = @{ pages = @{}; modules = @{}; templates = @{}; labelsEs = @{}; fieldEs = @{}; uiEs = @{} }
    $shared = Join-Path (Split-Path -Parent $Path) 'labels-es.json'
    if (Test-Path -LiteralPath $shared) { $sj = (Read-Text $shared) | ConvertFrom-Json; foreach ($p in $sj.labelsEs.PSObject.Properties) { $out.labelsEs[$p.Name] = [string]$p.Value }; if ($sj.PSObject.Properties['uiEs']) { foreach ($p in $sj.uiEs.PSObject.Properties) { $out.uiEs[$p.Name] = [string]$p.Value } } }
    if (-not (Test-Path -LiteralPath $Path)) { return $out }
    $j = (Read-Text $Path) | ConvertFrom-Json
    foreach ($sec in 'pages', 'modules', 'templates', 'labelsEs') {
        if ($j.PSObject.Properties[$sec]) {
            foreach ($p in $j.$sec.PSObject.Properties) {
                $h = @{}; if ($p.Value -is [string]) { $out[$sec][$p.Name] = $p.Value; continue }
                foreach ($q in $p.Value.PSObject.Properties) { $h[$q.Name] = $q.Value }
                $out[$sec][$p.Name] = $h
            }
        }
    }
    return $out
}

function Get-SubPageKind([string]$Route) {
    $last = ($Route.Trim('/') -split '/')[-1]
    if ($last -match '^(add|new|create)-') { return 'add' }
    if ($last -match '^edit-') { return 'edit' }
    if ($last -match '(^|-)print(-|$)') { return 'print' }
    if ($last -match '(^|-)import(-|$)') { return 'import' }
    if ($last -match '(^|-)(details?|view)(-|$)') { return 'details' }
    return 'other'
}

function Get-RouteWords([string]$Route) {
    $stop = @('add', 'edit', 'new', 'create', 'details', 'detail', 'view', 'print', 'import', 'form', 'report', 'reports', 'list', 'my')
    $words = @(($Route.ToLowerInvariant() -split '[^a-z0-9]+') | Where-Object { $_ -and ($stop -notcontains $_) })
    return @($words | ForEach-Object { if ($_ -eq 'women') { 'woman' } elseif ($_ -eq 'men') { 'man' } elseif ($_ -match 'ies$') { $_ -replace 'ies$', 'y' } elseif ($_ -match 'ses$') { $_ -replace 'es$', '' } elseif ($_ -match 's$' -and $_ -notmatch 'ss$') { $_.Substring(0, $_.Length - 1) } else { $_ } })
}

# The endpoint codes of a page with the run-time controllers resolved: a call whose controller the service picks from a kind table is '*.Action'; it becomes the endpoint(s) of that action name whose controller
# shares the most words with the route (ReligiousWomen for /add-religious-woman, Council for /edit-council).
$script:SharedCallNotes = @{}; $script:SharedAttached = @{}
function Resolve-DynamicCodes($Codes, [string]$Route, $EpByAction) {
    $words = @(Get-RouteWords $Route); $out = New-Object System.Collections.Generic.List[string]
    foreach ($c in $Codes) {
        if (-not $c.StartsWith('*.')) { if (-not $out.Contains($c)) { $out.Add($c) }; continue }
        $act = $c.Substring(2); if (-not $EpByAction.ContainsKey($act)) { continue }
        $best = New-Object System.Collections.Generic.List[string]; $bestScore = 0
        foreach ($ep in $EpByAction[$act]) {
            $cw = @(Get-RouteWords (Get-HumanName $ep.Controller)); $s = @($cw | Where-Object { $words -contains $_ }).Count
            if ($s -gt $bestScore) { $best.Clear(); $bestScore = $s }
            if ($s -eq $bestScore -and $s -gt 0) { $best.Add($ep.Code) }
        }
        # several controllers of one kind family (Council, Commission, ... Activity) share the action: the first is listed, the others are named in its note
        if ($best.Count -gt 1) {
            $sorted = @($best | Sort-Object); $first = $sorted[0]
            if (-not $out.Contains($first)) { $out.Add($first) }
            foreach ($sb in $sorted) { $script:SharedAttached[$sb] = $true }
            $script:SharedCallNotes["$Route|$first"] = 'Same call for: ' + ((@($sorted | ForEach-Object { ($_ -split '\.')[0] }) -join ', ')) + '.'
        } elseif ($best.Count -eq 1 -and -not $out.Contains($best[0])) { $out.Add($best[0]) }
    }
    return , $out.ToArray()
}

# The menu route that owns a route the menu does not list: the menu page of the same routes file that shares the most words, else the one menu page of that file, else the best word match in the whole menu.
function Get-OwnerRoute([string]$Route, [string]$RoutesFile, $MenuByFile, $AllMenuRoutes) {
    $w = @(Get-RouteWords $Route)
    $best = $null; $bestScore = 0
    $cands = @(if ($MenuByFile.ContainsKey($RoutesFile)) { $MenuByFile[$RoutesFile] })
    foreach ($c in $cands) { $s = @(Get-RouteWords $c | Where-Object { $w -contains $_ }).Count; if ($s -gt $bestScore) { $best = $c; $bestScore = $s } }
    if ($best) { return $best }
    if ($cands.Count -eq 1) { return $cands[0] }
    foreach ($c in $AllMenuRoutes) { if ($c -eq '/') { continue }; $s = @(Get-RouteWords $c | Where-Object { $w -contains $_ }).Count; if ($s -gt $bestScore) { $best = $c; $bestScore = $s } }
    if ($best) { return $best }
    if ($cands.Count -gt 0) { return $cands[0] }
    return '/'
}

function Get-TitleCase([string]$Text) { return (Get-Culture).TextInfo.ToTitleCase($Text) }

# Joins the items while the text stays within $Max characters; stops before the item that would not fit.
function Join-Limited($Items, [string]$Label, [int]$Max) {
    $list = @($Items | Where-Object { $_ }); if ($list.Count -eq 0) { return $null }
    $text = "${Label}: "; $first = $true; $n = 0
    foreach ($i in $list) { $add = $(if ($first) { '' } else { ', ' }) + $i; if (($text + $add).Length -gt $Max) { break }; $text += $add; $first = $false; $n++ }
    if ($n -eq 0) { return $null }
    return $text + '.'
}

# ==== merge: the catalog (v2: route driven) ======================================================================================================================================

# Builds the pages (menu pages and the sub-pages of the routes the menu does not list), their fields, actions, file rules and related pages, the endpoints and the terms, and the coverage numbers.
function New-Catalog([string]$Root, [string]$P, $Menu, $FE, $BE, $Msg, [int]$NoteMax, $Cur) {
    $gaps = [ordered]@{ PagesWithoutDescription = @(); PagesWithoutEndpoint = @(); EndpointsWithoutPage = @(); PagesWithoutFrontend = @(); RoutesNotParsed = 0; EndpointsWithoutSummary = @()
                        FeaturesWithoutMenuPage = @(); DynamicLabelsSkipped = 0; UnresolvedLimits = 0; PlaceholderPages = @(); PagesNotCurated = @() }
    $active = @($Menu.Rows | Where-Object { $_.IsActive -eq 1 })
    $byId = @{}; foreach ($r in $active) { $byId[[int]$r.Id] = $r }
    $codeOf = @{}; $used = @{}
    foreach ($r in $active) {
        $isPage = -not [string]::IsNullOrWhiteSpace($r.RoutePath)
        $c = if ($isPage) { if ($r.RoutePath -eq '/') { 'dashboard' } else { ConvertTo-Slug $r.RoutePath } } else { 'group-' + (ConvertTo-Slug $r.Title) }
        if ($used.ContainsKey($c)) { $c = "$c-$($r.Id)" }
        $used[$c] = $true; $codeOf[[int]$r.Id] = $c
    }
    $codeOfRoute = @{}; foreach ($r in $active) { if (-not [string]::IsNullOrWhiteSpace($r.RoutePath)) { $codeOfRoute[[string]$r.RoutePath] = $codeOf[[int]$r.Id] } }
    $epByCode = @{}; foreach ($ep in $BE.Endpoints) { $epByCode[$ep.Code] = $ep }
    $epByAction = @{}; foreach ($ep in $BE.Endpoints) { if (-not $epByAction.ContainsKey($ep.Action)) { $epByAction[$ep.Action] = New-Object System.Collections.Generic.List[object] }; $epByAction[$ep.Action].Add($ep) }

    # feature endpoints of each menu page (the [FeatureAccess] link; the fallback for what the call graph cannot tie to a route)
    $epByFeatureId = @{}; $linkedAny = @{}
    foreach ($ep in $BE.Endpoints) {
        $ids = @()
        if ($ep.Feature -and $BE.Features.ContainsKey($ep.Feature)) { $ids += $BE.Features[$ep.Feature] }
        if ($ep.AlsoFeature -and $ep.Method -eq 'GET' -and $BE.Features.ContainsKey($ep.AlsoFeature)) { $ids += $BE.Features[$ep.AlsoFeature] }
        foreach ($id in $ids) {
            if ($byId.ContainsKey($id) -and -not [string]::IsNullOrWhiteSpace($byId[$id].RoutePath)) {
                if (-not $epByFeatureId.ContainsKey($id)) { $epByFeatureId[$id] = New-Object System.Collections.Generic.List[object] }
                $epByFeatureId[$id].Add($ep)
            }
        }
        if (-not $ep.Summary) { $gaps.EndpointsWithoutSummary += $ep.Code }
    }
    $gaps.FeaturesWithoutMenuPage = @($BE.Features.GetEnumerator() | Where-Object { -not $byId.ContainsKey([int]$_.Value) -and [int]$_.Value -gt 0 } | Sort-Object Value | ForEach-Object { "$($_.Key)=$($_.Value)" })

    # frontend: routes, call graph, form rules
    $rt = Get-FrontendRoutes $FE; $gaps.RoutesNotParsed = $rt.Unparsed
    $routeByPath = @{}; foreach ($x in $rt.Routes) { if (-not $routeByPath.ContainsKey($x.Route)) { $routeByPath[$x.Route] = $x } }
    $serviceIndex = Get-ServiceCallIndex $FE $epByCode; $hookIndex = Get-HookIndex $FE
    $zodSchemas = Get-ZodSchemaIndex $FE $FE.Limits (Get-FrontendMessageIndex $FE); $staticOptions = Get-StaticOptionIndex $FE; $consts = Get-ConstantIndex $FE; $arrays = Get-StringArrayIndex $FE
    $limits = Get-BackendLimitIndex $Root $P; $validators = Get-ValidatorIndex $Root $P $limits; $dtoParents = Get-DtoParentIndex $Root $P
    $api = [ordered]@{ Matched = 0; NoBackendRule = 0; RequiredFromApi = 0; RequiredOnlyInForm = 0; MaxFromApi = 0; MaxDiffers = 0; Notes = (New-Object System.Collections.Generic.List[string]) }

    # menu routes per routes file, to find the owner of a sub-route
    $menuByFile = @{}; $menuRoutes = New-Object System.Collections.Generic.List[string]
    foreach ($r in $active) {
        if ([string]::IsNullOrWhiteSpace($r.RoutePath)) { continue }
        $menuRoutes.Add([string]$r.RoutePath)
        if ($routeByPath.ContainsKey([string]$r.RoutePath)) { $rf = $routeByPath[[string]$r.RoutePath].RoutesFile; if (-not $menuByFile.ContainsKey($rf)) { $menuByFile[$rf] = New-Object System.Collections.Generic.List[string] }; $menuByFile[$rf].Add([string]$r.RoutePath) }
    }
    $subRoutes = @($rt.Routes | Where-Object { -not $_.Placeholder -and $_.Route -ne '/' -and -not ($menuRoutes -contains $_.Route) } | Sort-Object Route -Unique)
    $gaps.PlaceholderPages = @($rt.Routes | Where-Object { $_.Placeholder } | ForEach-Object { $_.Route })

    # one work item per route: the menu pages first (menu order), then the sub-routes
    $items = New-Object System.Collections.Generic.List[object]
    foreach ($r in $active) {
        if ([string]::IsNullOrWhiteSpace($r.RoutePath)) { continue }
        $items.Add([pscustomobject]@{ Route = [string]$r.RoutePath; Menu = $r; Owner = $null; Sub = $false })
    }
    foreach ($s in $subRoutes) {
        $ownerRoute = if ($Cur.pages.ContainsKey($s.Route) -and $Cur.pages[$s.Route].ContainsKey('owner')) { [string]$Cur.pages[$s.Route].owner } else { Get-OwnerRoute $s.Route $s.RoutesFile $menuByFile $menuRoutes }
        $items.Add([pscustomobject]@{ Route = $s.Route; Menu = $null; Owner = $ownerRoute; Sub = $true })
    }

    $work = @{}   # route -> computed content
    $precise = @{}   # routes file -> set of endpoint codes some route of that file calls
    foreach ($it in $items) {
        $ri = if ($routeByPath.ContainsKey($it.Route)) { $routeByPath[$it.Route] } else { $null }
        $w = [pscustomobject]@{ Info = $ri; Content = $null; Codes = @(); Wide = @() }
        if ($ri -and $ri.File) {
            $ui = Get-ImportClosure $FE $ri.File '/(pages|components|partials)/' 4
            $w.Wide = Get-ImportClosure $FE $ri.File '/(pages|components|partials|validators)/' 4
            $w.Content = Get-PageContent $FE $ui $zodSchemas $staticOptions $consts $arrays $it.Route
            $w.Codes = Resolve-DynamicCodes (Get-PageEndpoints $ui $hookIndex $serviceIndex) $it.Route $epByAction
            if (-not $precise.ContainsKey($ri.RoutesFile)) { $precise[$ri.RoutesFile] = @{} }
            foreach ($c in $w.Codes) { $precise[$ri.RoutesFile][$c] = $true }
        }
        $work[$it.Route] = $w
    }

    # menu path of every menu page, as the sidebar shows it: the section header (a Kind 0 row; it owns the rows that follow it in menu order), the group (a row with a route-less parent) and the page
    $dict = $Cur.uiEs
    $menuPathEn = @{}; $menuPathEs = @{}; $titleOfRoute = @{}; $titleEsOfRoute = @{}
    $titleEsOfRow = { param($row) $c = $codeOf[[int]$row.Id]; $m = if ($row.Kind -eq 0 -or [string]::IsNullOrWhiteSpace($row.RoutePath)) { $Cur.modules[$c] } else { $Cur.pages[[string]$row.RoutePath] }; if ($m -is [hashtable] -and $m.ContainsKey('titleEs') -and $m.titleEs) { [string]$m.titleEs } else { [string]$row.Title } }
    $mainEn = Get-UiWord $dict 'mainMenu' $false; $mainEs = Get-UiWord $dict 'mainMenu' $true
    $headerRow = $null
    foreach ($r in @($active | Sort-Object { [int]$_.SortOrder }, { [int]$_.Id })) {
        if ($r.Kind -eq 0) { $headerRow = $r; continue }
        if ([string]::IsNullOrWhiteSpace($r.RoutePath)) { continue }
        $chainEn = New-Object System.Collections.Generic.List[string]; $chainEs = New-Object System.Collections.Generic.List[string]
        $chainEn.Add([string]$r.Title); $chainEs.Add((& $titleEsOfRow $r))
        $up = $r; $n = 0
        while ($null -ne $up.ParentId -and $byId.ContainsKey([int]$up.ParentId) -and $n -lt 4) { $up = $byId[[int]$up.ParentId]; $chainEn.Insert(0, [string]$up.Title); $chainEs.Insert(0, (& $titleEsOfRow $up)); $n++ }
        if ($headerRow -and $headerRow.Title -ne $chainEn[0]) { $chainEn.Insert(0, [string]$headerRow.Title); $chainEs.Insert(0, (& $titleEsOfRow $headerRow)) }
        $chainEn.Insert(0, $mainEn); $chainEs.Insert(0, $mainEs)
        $menuPathEn[[string]$r.RoutePath] = $chainEn -join ' > '; $menuPathEs[[string]$r.RoutePath] = $chainEs -join ' > '
        $titleOfRoute[[string]$r.RoutePath] = [string]$r.Title; $titleEsOfRoute[[string]$r.RoutePath] = (& $titleEsOfRow $r)
    }
    foreach ($it in $items) {
        if ($it.Sub) {
            $pc = if ($Cur.pages.ContainsKey($it.Route)) { $Cur.pages[$it.Route] } else { @{} }
            $titleOfRoute[$it.Route] = $(if ($pc.ContainsKey('titleEn')) { [string]$pc.titleEn } else { Get-TitleCase (($it.Route.Trim('/') -replace '[/-]+', ' ')) })
        }
    }
    # which page leads to which: every button, link, row-menu item and row click of a page that names a route (the openers of the add, edit, import, details and print pages)
    $ownerOfRoute = @{}; foreach ($it in $items) { if ($it.Sub -and $it.Owner) { $ownerOfRoute[$it.Route] = [string]$it.Owner } }
    $opens = @{}
    foreach ($it in $items) {
        $w0 = $work[$it.Route]; if (-not $w0.Content) { continue }
        $u = $w0.Content.Ui
        $add = {
            param($target, $kind, $label, $right)
            if (-not $target -or $target -eq $it.Route) { return }
            if (-not $opens.ContainsKey($target)) { $opens[$target] = New-Object System.Collections.Generic.List[object] }
            foreach ($x in $opens[$target]) { if ($x.From -eq $it.Route -and $x.Kind -eq $kind -and $x.Label -eq $label) { return } }
            $opens[$target].Add([pscustomobject]@{ From = $it.Route; Kind = $kind; Label = $label; Right = $right })
        }
        foreach ($b in $u.Buttons) { & $add $b.Target $b.Kind $b.Label $b.Right }
        foreach ($b in $u.RowItems) { & $add $b.Target 'row' $b.Label $b.Right }
        if ($u.RowClick) { & $add $u.RowClick 'click' '' '' }
    }

    $pages = New-Object System.Collections.Generic.List[object]
    $stats = [ordered]@{ Pages = 0; SubPages = 0; Modules = 0; Fields = 0; Actions = 0; FileRules = 0; PagesWithFields = 0; PagesWithActions = 0; PlaceholderPages = 0 }
    $perPage = New-Object System.Collections.Generic.List[object]; $coverage = New-Object System.Collections.Generic.List[object]
    $attached = @{}; $childrenOf = @{}

    # modules and menu pages in menu order, then the sub-pages
    $order = New-Object System.Collections.Generic.List[object]
    foreach ($r in $active) { $order.Add([pscustomobject]@{ Menu = $r; Route = $(if ([string]::IsNullOrWhiteSpace($r.RoutePath)) { $null } else { [string]$r.RoutePath }); Sub = $false; Owner = $null }) }
    foreach ($s in $items | Where-Object { $_.Sub }) { $order.Add([pscustomobject]@{ Menu = $null; Route = $s.Route; Sub = $true; Owner = $s.Owner }) }
    $subIndex = 0
    foreach ($o in $order) {
        $r = $o.Menu; $route = $o.Route; $isSub = $o.Sub
        if (-not $isSub -and -not $route) {
            # a module (a group in the menu)
            $code = $codeOf[[int]$r.Id]; $parentCode = $null
            if ($null -ne $r.ParentId -and $codeOf.ContainsKey([int]$r.ParentId)) { $parentCode = $codeOf[[int]$r.ParentId] }
            $mc = if ($Cur.modules.ContainsKey($code)) { $Cur.modules[$code] } else { @{} }
            $page = [ordered]@{ code = $code; parent = $parentCode; kind = 0; route = $null; titleEn = $r.Title; titleEs = $(if ($mc.ContainsKey('titleEs')) { [string]$mc.titleEs } else { '' })
                                purposeEn = $(if ($mc.ContainsKey('purposeEn')) { [string]$mc.purposeEn } else { $null }); sourceFeatureId = [int]$r.Id; sortOrder = [int]$r.SortOrder }
            if ($mc.ContainsKey('purposeEs')) { $page['purposeEs'] = [string]$mc.purposeEs }
            $stats.Modules++; $pages.Add($page); continue
        }
        $w = $work[$route]; $ri = $w.Info; $content = $w.Content
        $pcur = if ($Cur.pages.ContainsKey($route)) { $Cur.pages[$route] } else { @{} }
        $stats.Pages++
        if ($isSub) { $stats.SubPages++ }
        $subKind = if ($isSub) { Get-SubPageKind $route } else { $null }
        $code = if ($isSub) { ConvertTo-Slug $route } else { $codeOf[[int]$r.Id] }
        if ($isSub -and ($used.ContainsKey($code))) { $code = "sub-$code" }
        $used[$code] = $true
        $ownerCode = $null; $ownerRoute = $null; $ownerTitle = $null; $ownerTitleEs = ''
        if ($isSub) {
            $ownerRoute = $o.Owner; $ownerCode = if ($codeOfRoute.ContainsKey($ownerRoute)) { $codeOfRoute[$ownerRoute] } elseif ($routeByPath.ContainsKey($ownerRoute)) { ConvertTo-Slug $ownerRoute } else { $null }
            $ownerRow = $active | Where-Object { $_.RoutePath -eq $ownerRoute } | Select-Object -First 1; $ownerTitle = if ($ownerRow) { $ownerRow.Title } elseif ($Cur.pages.ContainsKey($ownerRoute) -and $Cur.pages[$ownerRoute].ContainsKey('titleEn')) { [string]$Cur.pages[$ownerRoute].titleEn } else { Get-TitleCase (($ownerRoute.Trim('/') -replace '[/-]+', ' ')) }
            $oc = if ($Cur.pages.ContainsKey($ownerRoute)) { $Cur.pages[$ownerRoute] } else { @{} }; if ($oc.ContainsKey('titleEs')) { $ownerTitleEs = [string]$oc.titleEs }
        }
        $parentCode = $null
        if ($isSub) { $parentCode = $ownerCode } elseif ($null -ne $r.ParentId -and $codeOf.ContainsKey([int]$r.ParentId)) { $parentCode = $codeOf[[int]$r.ParentId] }
        $title = if ($isSub) { if ($pcur.ContainsKey('titleEn')) { [string]$pcur.titleEn } else { Get-TitleCase (($route.Trim('/') -replace '[/-]+', ' ')) } } else { [string]$r.Title }
        $titleEs = ''
        if ($pcur.ContainsKey('titleEs')) { $titleEs = [string]$pcur.titleEs }
        elseif ($isSub -and $Cur.templates.ContainsKey($subKind) -and $Cur.templates[$subKind].ContainsKey('titleEs') -and $ownerTitleEs) { $titleEs = ([string]$Cur.templates[$subKind].titleEs).Replace('{owner}', $ownerTitleEs) }

        # actions: what the page's code calls (call graph), plus, for a menu page, the endpoints of its feature that no route of its routes file claims
        $eps = New-Object System.Collections.Generic.List[object]; $have = @{}
        foreach ($c in $w.Codes) { if ($epByCode.ContainsKey($c) -and -not $have.ContainsKey($c)) { $eps.Add($epByCode[$c]); $have[$c] = $true } }
        if (-not $isSub) {
            $claimed = if ($ri -and $precise.ContainsKey($ri.RoutesFile)) { $precise[$ri.RoutesFile] } else { @{} }
            if ($epByFeatureId.ContainsKey([int]$r.Id)) { foreach ($ep in $epByFeatureId[[int]$r.Id]) { if (-not $have.ContainsKey($ep.Code) -and -not $claimed.ContainsKey($ep.Code)) { $eps.Add($ep); $have[$ep.Code] = $true } } }
        }
        # a page with many calls lists every call that changes something and at most five of the read calls (lists, lookups, details): the read calls say nothing the screen does not, and they are the bulk of the largest packs
        if ($eps.Count -gt 12) {
            $kept = New-Object System.Collections.Generic.List[object]; $readsKept = 0
            foreach ($ep in $eps) { if ((Get-ActionClass $ep).Verb -ne 'read') { $kept.Add($ep) } elseif ($readsKept -lt 5) { $kept.Add($ep); $readsKept++ } }
            $eps = $kept
        }
        $actions = New-Object System.Collections.Generic.List[object]; $codes = @{}; $dtoRules = @{}
        foreach ($ep in $eps) {
            $cls = Get-ActionClass $ep
            $ac = $ep.Action; if ($codes.ContainsKey($ac)) { $ac = "$($ep.Controller).$($ep.Action)" }; $codes[$ac] = $true
            $atitle = Format-PackText $(if ($ep.Summary) { $ep.Summary } else { Get-HumanName $ep.Action }) 200
            $note = $null
            if ($NoteMax -gt 0 -and $cls.Verb -ne 'read' -and $ep.Description -and $ep.Description -ne $ep.Summary) {
                # a note is kept only when it says something the action title does not (at least four words that are not in the title), and at most $NoteMax characters
                $tw = @(([string]$ep.Summary).ToLowerInvariant() -split '\W+' | Where-Object { $_ }); $nw = @(([string]$ep.Description).ToLowerInvariant() -split '\W+' | Where-Object { $_.Length -gt 3 -and $tw -notcontains $_ })
                if ($nw.Count -ge 4 -or $cls.Destructive -or $cls.Verb -in 'delete', 'approve') { $note = Get-ShortNote $ep.Description $NoteMax }
            }
            if ($script:SharedCallNotes.ContainsKey("$route|$($ep.Code)")) { $note = (@($note, $script:SharedCallNotes["$route|$($ep.Code)"]) | Where-Object { $_ }) -join ' ' }
            $actions.Add([ordered]@{ code = $ac; titleEn = $atitle; titleEs = ''; descriptionEn = $note; verb = $cls.Verb; right = $cls.Right; risk = $cls.Risk; confirm = $cls.Confirm
                                     destructive = $cls.Destructive; endpoint = $ep.Code; sortOrder = $actions.Count + 1 })
            $attached[$ep.Code] = $true
            if ($ep.Dto -and $ep.Method -ne 'GET') { foreach ($kv in (Get-DtoRules $ep.Dto $validators $dtoParents).GetEnumerator()) { if (-not $dtoRules.ContainsKey($kv.Key)) { $dtoRules[$kv.Key] = $kv.Value } elseif ($kv.Value.required) { $dtoRules[$kv.Key] = $kv.Value } } }
        }
        # fields, with the API rules merged in
        $fields = @(); $tabs = @(); $columns = @(); $filters = @(); $buttons = @(); $rowMenu = @(); $usesState = $false
        if ($content) {
            $fields = @($content.Fields)
            $tabs = @($content.Tabs)
            $columns = @($content.Columns)
            $filters = @($content.Filters)
            $buttons = @($content.Buttons | Where-Object { $_ -notmatch '^(Cancel|Close|Back|No|Yes|OK|Retry)$' })
            $rowMenu = @($content.RowMenu)
            $usesState = $content.UsesLocationState
            $gaps.DynamicLabelsSkipped += $content.DynamicLabels; $gaps.UnresolvedLimits += $content.UnresolvedLimits
            if ($fields.Count -gt 0) { Merge-BackendRules $fields $dtoRules $api }
        } elseif (-not $ri -and $route -ne '/') { $gaps.PagesWithoutFrontend += "$route ($title)" }
        $labelsEs = $Cur.labelsEs
        foreach ($fd in $fields) { if ($labelsEs.ContainsKey($fd.labelEn)) { $fd['labelEs'] = [string]$labelsEs[$fd.labelEn] } }
        $fieldsOut = @(); foreach ($fd in $fields) { $c2 = [ordered]@{}; foreach ($k in $fd.Keys) { if ($k -notin 'zod', 'api') { $c2[$k] = $fd[$k] } }; if (-not $c2['labelEs']) { [void]$c2.Remove('labelEs') }; $fieldsOut += , $c2 }
        # file rules: those of the validator files this route reaches
        $files = @()
        if ($w.Wide) { $seenCode = @{}; foreach ($wf in $w.Wide) { if ($FE.FileRules.ContainsKey($wf.Rel)) { foreach ($fr in $FE.FileRules[$wf.Rel]) { if (-not $seenCode.ContainsKey($fr.code) -and ($fr.code -notmatch '-import($|-)' -or $route -match 'import')) { $seenCode[$fr.code] = $true; $files += , $fr } } } } }

        # purpose: curated wording, else a template (sub-pages), else the Swagger description of the page's own controller
        $baseEn = $null; $baseEs = $null; $curated = $false; $fromTemplate = $false
        if ($pcur.ContainsKey('purposeEn')) { $baseEn = [string]$pcur.purposeEn; $curated = $true }
        if ($pcur.ContainsKey('purposeEs')) { $baseEs = [string]$pcur.purposeEs }
        $isPlaceholder = $ri -and $ri.Placeholder
        if (-not $baseEn -and $isPlaceholder) {
            $tp = $Cur.templates['placeholder']; if ($tp) { $baseEn = [string]$tp.en; if (-not $baseEs) { $baseEs = [string]$tp.es } }; $stats.PlaceholderPages++
        }
        if (-not $baseEn -and -not $isSub -and -not $ri -and $route -ne '/' -and $eps.Count -eq 0) {
            # a menu row with no route in the app and no endpoint (for example a row added to the live menu before its screen exists): a short pack that says so
            $tp = $Cur.templates['unavailable']; if ($tp) { $baseEn = [string]$tp.en; if (-not $baseEs) { $baseEs = [string]$tp.es } }
        }
        if (-not $baseEn -and $isSub) {
            $tp = $Cur.templates[$subKind]
            if ($tp) {
                $ent = Get-TitleCase ((($route.Trim('/') -split '/')[-1]) -replace '^(add|new|create|edit)-', '' -replace '-(details?|view|print|import)$', '' -replace '-', ' ')
                $baseEn = ([string]$tp.en).Replace('{owner}', $ownerTitle).Replace('{entity}', $ent.ToLowerInvariant()); $fromTemplate = $true
                if (-not $baseEs -and $tp.ContainsKey('es') -and $ownerTitleEs) { $baseEs = ([string]$tp.es).Replace('{owner}', $ownerTitleEs) }
            }
        }
        if (-not $baseEn -and -not $isSub) {
            $ctrls = @($eps | ForEach-Object { $_.Controller } | Select-Object -Unique)
            $segSlug = ConvertTo-Slug (($route.TrimEnd('/') -split '/')[-1]); $titleSlug = ConvertTo-Slug ($title -replace "'", '')
            $own = @($ctrls | Where-Object { $cs = ConvertTo-Slug (Get-HumanName $_); @($segSlug, $titleSlug, $segSlug.TrimEnd('s'), $titleSlug.TrimEnd('s')) -contains $cs })
            $pick = if ($ctrls.Count -eq 1) { $ctrls[0] } elseif ($own.Count -ge 1) { $own[0] } else { $null }
            if ($pick) { $cc = $BE.Controllers | Where-Object { $_.Name -eq $pick } | Select-Object -First 1; if ($cc -and $cc.Description) { $baseEn = Format-PackText $cc.Description 300 } }
            if ($baseEn) { $gaps.PagesNotCurated += "$route ($title)" }
        }
        # the menu line: where the page is in the menu, or (a sub-page) what opens it; then the derived tail of what the page shows and offers (buttons and row menu with the routes they lead to)
        $menuEn = $null; $menuEs = $null
        $esTitleOf = { param($rt) if ($titleEsOfRoute.ContainsKey($rt)) { $titleEsOfRoute[$rt] } elseif ($Cur.pages.ContainsKey($rt) -and $Cur.pages[$rt].ContainsKey('titleEs') -and $Cur.pages[$rt].titleEs) { [string]$Cur.pages[$rt].titleEs } else { [string]$titleOfRoute[$rt] } }
        if (-not $isSub) {
            if ($menuPathEn.ContainsKey($route)) { $menuEn = (Get-UiWord $dict 'menu' $false) + ': ' + $menuPathEn[$route] + '.'; $menuEs = (Get-UiWord $dict 'menu' $true) + ': ' + $menuPathEs[$route] + '.' }
        } else {
            $ops = @()
            if ($opens.ContainsKey($route)) {
                $ops = @($opens[$route] | Where-Object { $_.From -ne $route } | Sort-Object @{ Expression = { if ($_.From -eq $ownerRoute) { 0 } else { 1 } } }, @{ Expression = { switch ($_.Kind) { 'button' { 0 } 'row' { 1 } 'click' { 2 } default { 3 } } } }, @{ Expression = { $_.From } }, @{ Expression = { $_.Label } } | Select-Object -First 3)
            }
            $anchor = $null
            foreach ($cand in @(@($ops | ForEach-Object { $_.From }) + @($ownerRoute))) { $a = $cand; $n = 0; while ($a -and -not $menuPathEn.ContainsKey($a) -and $n -lt 3) { $a = if ($ownerOfRoute.ContainsKey($a)) { $ownerOfRoute[$a] } else { $null }; $n++ }; if ($a -and $menuPathEn.ContainsKey($a)) { $anchor = $a; break } }
            $needs = $(if ($usesState -and $subKind -in 'edit', 'details') { ' ' + (Get-UiWord $dict 'needsRecord' $false) } else { '' }); $needsEs = $(if ($usesState -and $subKind -in 'edit', 'details') { ' ' + (Get-UiWord $dict 'needsRecord' $true) } else { '' })
            $mw = Get-UiWord $dict 'menu' $false; $mwEs = Get-UiWord $dict 'menu' $true; $nm = Get-UiWord $dict 'notMenuItem' $false; $nmEs = Get-UiWord $dict 'notMenuItem' $true
            $sentEn = @(); $sentEs = @()
            foreach ($from in @($ops | ForEach-Object { $_.From } | Select-Object -Unique | Select-Object -First 2)) {
                $ft = if ($titleOfRoute.ContainsKey($from)) { $titleOfRoute[$from] } else { Get-TitleCase (($from.Trim('/') -replace '[/-]+', ' ')) }
                $path1 = $from; $nn = 0; while ($path1 -and -not $menuPathEn.ContainsKey($path1) -and $nn -lt 3) { $path1 = if ($ownerOfRoute.ContainsKey($path1)) { $ownerOfRoute[$path1] } else { $null }; $nn++ }
                $whereEn = $(if ($path1 -and $menuPathEn.ContainsKey($path1)) { ' (' + $menuPathEn[$path1] + ')' } else { '' }); $whereEs = $(if ($path1 -and $menuPathEs.ContainsKey($path1)) { ' (' + $menuPathEs[$path1] + ')' } else { '' })
                $phEn = @(); $phEs = @()
                foreach ($kind in 'button', 'link', 'row', 'click') {
                    $grp = @($ops | Where-Object { $_.From -eq $from -and $_.Kind -eq $kind })
                    if ($grp.Count -eq 0) { continue }
                    $key = switch ($kind) { 'button' { 'button' } 'link' { 'link' } 'row' { 'rowAction' } default { 'rowClick' } }
                    $labEn = (@($grp | ForEach-Object { $_.Label } | Where-Object { $_ } | Select-Object -Unique) -join ' / ')
                    $labEs = $labEn   # the portal screens are English only: a Spanish answer names the buttons as they appear
                    $phEn += ((Get-UiWord $dict $key $false) -f $labEn); $phEs += ((Get-UiWord $dict $key $true) -f $labEs)
                }
                $sentEn += ((Get-UiWord $dict 'openFrom' $false) -f $ft) + $whereEn + ' ' + (Get-UiWord $dict 'with' $false) + ' ' + ($phEn -join (' ' + (Get-UiWord $dict 'or' $false) + ' ')) + '.'
                $sentEs += ((Get-UiWord $dict 'openFrom' $true) -f (& $esTitleOf $from)) + $whereEs + ' ' + (Get-UiWord $dict 'with' $true) + ' ' + ($phEs -join (' ' + (Get-UiWord $dict 'or' $true) + ' ')) + '.'
            }
            if ($ops.Count -gt 0) {
                $menuEn = "${mw}: $nm. $($sentEn -join ' ')$needs"
                $menuEs = "${mwEs}: $nmEs. $($sentEs -join ' ')$needsEs"
            } elseif ($ownerRoute -and $ownerRoute -ne '/') {
                $where = $(if ($anchor) { ' (' + $menuPathEn[$anchor] + ')' } else { '' }); $whereEs = $(if ($anchor) { ' (' + $menuPathEs[$anchor] + ')' } else { '' })
                $ot = if ($titleOfRoute.ContainsKey($ownerRoute)) { $titleOfRoute[$ownerRoute] } else { $ownerTitle }
                $menuEn = "${mw}: $nm. $((Get-UiWord $dict 'belongsTo' $false) -f $ot)$where.$needs"
                $menuEs = "${mwEs}: $nmEs. $((Get-UiWord $dict 'belongsTo' $true) -f (& $esTitleOf $ownerRoute))$whereEs.$needsEs"
            }            if ($ops.Count -gt 0 -and $fromTemplate -and $baseEn) { $baseEn = ($baseEn -replace '\s*Open it [^.]*\.', '').Trim() }
            if ($ops.Count -gt 0 -and $fromTemplate -and $baseEs) { $baseEs = ($baseEs -replace '\s*Se abre [^.]*\.', '').Trim() }
        }
        $purpose = $null; $purposeEs = $null; $uiMode = $(if ($subKind -eq 'add') { 'add' } elseif ($subKind -eq 'edit') { 'edit' } else { '' })
        if ($baseEn) { $b = Get-ShortNote $baseEn 480; $purpose = Format-PackText ((@($b, (Get-UiTail $content $menuEn $false $dict @{} (1000 - $b.Length - 1) $uiMode)) | Where-Object { $_ }) -join ' ') 1000 }
        if ($baseEs) { $b = Get-ShortNote $baseEs 480; $purposeEs = Format-PackText ((@($b, (Get-UiTail $content $menuEs $true $dict @{} (1000 - $b.Length - 1) $uiMode)) | Where-Object { $_ }) -join ' ') 1000 }
        if (-not $purpose) { $gaps.PagesWithoutDescription += "$route ($title)" }

        $related = New-Object System.Collections.Generic.List[string]
        if ($isSub -and $ownerCode) { $related.Add($ownerCode) }
        if ($pcur.ContainsKey('related')) { foreach ($rr in @($pcur.related)) { $rc = if ($codeOfRoute.ContainsKey([string]$rr)) { $codeOfRoute[[string]$rr] } else { ConvertTo-Slug ([string]$rr) }; if (-not $related.Contains($rc)) { $related.Add($rc) } } }
        if ($isSub -and $ownerCode) { if (-not $childrenOf.ContainsKey($ownerCode)) { $childrenOf[$ownerCode] = New-Object System.Collections.Generic.List[string] }; $childrenOf[$ownerCode].Add($code) }

        $sfid = if ($isSub) { $null } else { [int]$r.Id }
        $sort = if ($isSub) { $subIndex++; 10000 + $subIndex } else { [int]$r.SortOrder }
        $page = [ordered]@{ code = $code; parent = $parentCode; kind = 1; route = $route; titleEn = $title; titleEs = $titleEs; purposeEn = $purpose; purposeEs = $purposeEs; sourceFeatureId = $sfid; sortOrder = $sort }
        if (-not $purposeEs) { [void]$page.Remove('purposeEs') }
        $page['fields'] = $fieldsOut; $stats.Fields += $fieldsOut.Count; if ($fieldsOut.Count -gt 0) { $stats.PagesWithFields++ }
        $page['actions'] = $actions; $stats.Actions += $actions.Count; if ($actions.Count -gt 0) { $stats.PagesWithActions++ } else { $gaps.PagesWithoutEndpoint += "$route ($title)" }
        if ($files.Count -gt 0) { $page['files'] = $files; $stats.FileRules += $files.Count }
        $page['related'] = $related
        $pages.Add($page)

        # strict thin: no purpose; a form with no rule evidence at all; an action or endpoint without a description
        $reasons = New-Object System.Collections.Generic.List[string]
        if (-not $purpose) { $reasons.Add('no purpose text') }
        $evidence = @($fields | Where-Object { $_['required'] -or $null -ne $_['maxLength'] -or $_['pattern'] }).Count
        if ($fields.Count -gt 0 -and $evidence -eq 0) { $reasons.Add('form fields without any rule') }
        $noSummary = @($eps | Where-Object { -not $_.Summary }).Count
        if ($noSummary -gt 0) { $reasons.Add("$noSummary endpoint(s) without a summary") }
        $coverage.Add([pscustomobject]@{ Route = $route; Title = $title; Sub = $isSub; Placeholder = [bool]$isPlaceholder; Purpose = [bool]$purpose; Curated = [bool]$curated; Fields = $fields.Count
                                         FieldsRequired = @($fields | Where-Object { $_['required'] }).Count; FieldsWithLimit = @($fields | Where-Object { $null -ne $_['maxLength'] -or $_['pattern'] }).Count; FieldsApi = @($fields | Where-Object { $_['api'] }).Count
                                         Actions = $actions.Count; Endpoints = $eps.Count; EndpointsNoSummary = $noSummary; TitleEs = [bool]$titleEs; PurposeEs = [bool]$baseEs; TextNoLimit = @($fields | Where-Object { $_['type'] -in 'Text', 'Email', 'Phone', 'Url', 'Password' -and $null -eq $_['maxLength'] -and -not $_['pattern'] }).Count; Thin = ($reasons.Count -gt 0); Reasons = ($reasons -join '; '); MenuPath = [bool]($menuEn -and $menuEn.Length -gt 12); Buttons = $(if ($content) { @($content.Ui.Buttons).Count } else { 0 }); RowItems = $(if ($content) { @($content.Ui.RowItems).Count } else { 0 }); SourceButtons = $(if ($content) { [int]$content.SourceButtons } else { 0 }); SourceControls = $(if ($content) { [int]$content.SourceControls } else { 0 }); SourceControlNames = $(if ($content) { [int]$content.SourceControlNames } else { 0 }); DynamicLabels = $(if ($content) { [int]$content.DynamicLabels } else { 0 }); Opener = [bool]($isSub -and $menuEn -match 'Open it from') })
        $perPage.Add([pscustomobject]@{ Route = $route; Fields = $fields.Count; Actions = $actions.Count; Files = $files.Count; Described = [bool]$purpose })
    }
    # related pages of a menu page: the sub-pages that name it as owner (the form, details and import screens), at most eight, add and edit first
    foreach ($pg in $pages) {
        if ($pg.kind -eq 1 -and $childrenOf.ContainsKey($pg.code)) {
            $kids = @($childrenOf[$pg.code] | Sort-Object { if ($_ -match '^(add|new|create)-') { 0 } elseif ($_ -match '^edit-') { 1 } else { 2 } }, { $_ } | Select-Object -First 8)
            foreach ($k in $kids) { if (-not $pg['related'].Contains($k)) { $pg['related'].Add($k) } }
        }
        if ($pg.kind -eq 1 -and $pg['related'].Count -eq 0) { $pg.Remove('related') }
    }
    foreach ($ep in $BE.Endpoints) { if (-not $attached.ContainsKey($ep.Code) -and -not $script:SharedAttached.ContainsKey($ep.Code)) { $gaps.EndpointsWithoutPage += $(if ($ep.Feature) { "$($ep.Code) (feature $($ep.Feature))" } else { "$($ep.Code) (no [FeatureAccess])" }) } }
    $endpoints = New-Object System.Collections.Generic.List[object]
    foreach ($ep in $BE.Endpoints) {
        $s = if ($ep.Description) { $ep.Description } else { $ep.Summary }
        $endpoints.Add([ordered]@{ code = $ep.Code; service = $P; controller = $ep.Controller; action = $ep.Action; method = $ep.Method; route = $ep.Route; summary = (Format-PackText $s 500); procedure = $null; procedureActionId = $null })
    }
    return [pscustomobject]@{ Pages = $pages; Endpoints = $endpoints; Terms = $Msg.Terms; Gaps = $gaps; Stats = $stats; PerPage = $perPage; Coverage = $coverage.ToArray(); Api = $api; MenuRouteCount = $menuRoutes.Count; RouteCount = $rt.Routes.Count }
}

# Cross-check against the architecture catalogue (read only): routes and controller actions it names that the extraction did not find, and the other way round.
function Get-CrossCheck([string]$Root, [string]$P, $Catalog, $BE) {
    $out = [ordered]@{}
    $pagesMd = Join-Path $Root ".claude\architecture\$P\pages.md"
    if (Test-Path -LiteralPath $pagesMd) {
        $t = Read-Text $pagesMd
        $routesInDoc = @{}; foreach ($m in [regex]::Matches($t, '`(/[a-z0-9][a-z0-9\-/]*)`')) { $routesInDoc[$m.Groups[1].Value] = $true }
        $menuRoutes = @($Catalog.Pages | Where-Object { $_.route -and $_.route -ne '/' } | ForEach-Object { $_.route })
        $out.MenuPagesNotNamedInPagesMd = @($menuRoutes | Where-Object { -not $routesInDoc.ContainsKey($_) })
        $out.PagesMdRoutesCount = $routesInDoc.Count
    }
    $epMd = Join-Path $Root ".claude\architecture\$P\endpoints.md"
    if (Test-Path -LiteralPath $epMd) {
        $t = Read-Text $epMd
        $docPairs = @{}; foreach ($m in [regex]::Matches($t, '(?m)^\|\s*(\w+)\s*\|\s*`(\w+)`')) { $docPairs["$($m.Groups[1].Value).$($m.Groups[2].Value)"] = $true }
        $codePairs = @{}; foreach ($e in $BE.Endpoints) { $codePairs[$e.Code] = $true }
        $out.EndpointsInDocNotInCode = @($docPairs.Keys | Where-Object { -not $codePairs.ContainsKey($_) } | Sort-Object)
        $out.EndpointsInCodeNotInDoc = @($codePairs.Keys | Where-Object { -not $docPairs.ContainsKey($_) } | Sort-Object)
        $out.EndpointsMdCount = $docPairs.Count
    }
    return $out
}

# ==== drift snapshot ============================================================================================================================================================

# JSON with a fixed layout, the same bytes on Windows PowerShell and PowerShell 7 (ConvertTo-Json differs between them): keys in the order given, non-ASCII escaped, LF line ends. The first $IndentLevels
# levels are indented over several lines (two spaces); deeper values are one compact line, so a page or an endpoint is one line of the snapshot.
function ConvertTo-StableJson($Value, [int]$IndentLevels = 0, [int]$Level = 0) {
    $sb = New-Object System.Text.StringBuilder
    $write = $null
    $write = {
        param($v, [int]$lvl)
        $indent = $lvl -lt $IndentLevels
        if ($null -eq $v) { [void]$sb.Append('null'); return }
        if ($v -is [bool]) { [void]$sb.Append($(if ($v) { 'true' } else { 'false' })); return }
        if ($v -is [int] -or $v -is [long]) { [void]$sb.Append([string]$v); return }
        if ($v -is [string]) {
            [void]$sb.Append('"')
            foreach ($ch in $v.ToCharArray()) {
                $c = [int]$ch
                if ($ch -eq '"') { [void]$sb.Append('\"') } elseif ($ch -eq '\') { [void]$sb.Append('\\') }
                elseif ($c -eq 10) { [void]$sb.Append('\n') } elseif ($c -eq 13) { [void]$sb.Append('\r') } elseif ($c -eq 9) { [void]$sb.Append('\t') }
                elseif ($c -lt 32 -or $c -gt 126) { [void]$sb.Append('\u' + $c.ToString('x4')) } else { [void]$sb.Append($ch) }
            }
            [void]$sb.Append('"'); return
        }
        if ($v -is [System.Collections.IDictionary]) {
            $keys = @($v.Keys)
            if ($keys.Count -eq 0) { [void]$sb.Append('{}'); return }
            [void]$sb.Append('{'); $first = $true
            foreach ($k in $keys) {
                if (-not $first) { [void]$sb.Append(',') }
                $first = $false
                if ($indent) { [void]$sb.Append("`n").Append('  ' * ($lvl + 1)) }
                & $write ([string]$k) 99; [void]$sb.Append(':'); if ($indent) { [void]$sb.Append(' ') }
                & $write $v[$k] ($lvl + 1)
            }
            if ($indent) { [void]$sb.Append("`n").Append('  ' * $lvl) }
            [void]$sb.Append('}'); return
        }
        $count = 0; foreach ($i in $v) { $count++ }
        if ($count -eq 0) { [void]$sb.Append('[]'); return }
        [void]$sb.Append('['); $first = $true
        foreach ($i in $v) {
            if (-not $first) { [void]$sb.Append(',') }
            $first = $false
            if ($indent) { [void]$sb.Append("`n").Append('  ' * ($lvl + 1)) }
            & $write $i ($lvl + 1)
        }
        if ($indent) { [void]$sb.Append("`n").Append('  ' * $lvl) }
        [void]$sb.Append(']')
    }
    & $write $Value $Level
    return $sb.ToString()
}

# The first $Chars hex characters of the SHA-256 of the compact stable JSON of a value.
function Get-ContentHash($Value, [int]$Chars = 64) {
    $bytes = [System.Text.Encoding]::UTF8.GetBytes((ConvertTo-StableJson $Value))
    $hex = ([BitConverter]::ToString([System.Security.Cryptography.SHA256]::Create().ComputeHash($bytes)) -replace '-', '').ToLowerInvariant()
    return $hex.Substring(0, $Chars)
}

# The items sorted by one text property with the ordinal comparer (the same order on every machine and culture). The property is unique in every list that is sorted.
function Get-OrdinalSorted($Items, [string]$Key) {
    $list = New-Object 'System.Collections.Generic.List[object]'
    if ($null -ne $Items) { foreach ($i in $Items) { $list.Add($i) } }
    $by = $Key
    $list.Sort([System.Comparison[object]]{ param($x, $y) $c = [string]::CompareOrdinal([string]$x.$by, [string]$y.$by); if ($c -ne 0) { return $c }; return [string]::CompareOrdinal((ConvertTo-StableJson $x), (ConvertTo-StableJson $y)) })
    return , $list.ToArray()
}
# The snapshot of one portal's catalog (see -WriteSnapshot). Everything that reaches the catalog for a page is in its hashes; lists are hashed in code order so the file order of the sources does not matter.
function New-Snapshot([string]$P, $Cat) {
    $epByCode = @{}
    foreach ($e in $Cat.Endpoints) { $epByCode[[string]$e.code] = $e }
    $pages = New-Object System.Collections.Generic.List[object]
    foreach ($pg in (Get-OrdinalSorted $Cat.Pages 'code')) {
        $fields = @(); $actions = @(); $files = @()
        if ($pg.Contains('fields')) { $fields = Get-OrdinalSorted $pg['fields'] 'code' }
        if ($pg.Contains('actions')) { $actions = Get-OrdinalSorted $pg['actions'] 'code' }
        if ($pg.Contains('files')) { $files = Get-OrdinalSorted $pg['files'] 'code' }
        $epCodes = @($actions | Where-Object { $_.endpoint } | ForEach-Object { [string]$_.endpoint } | Sort-Object -Unique)
        $epRecords = @($epCodes | ForEach-Object { if ($epByCode.ContainsKey($_)) { $e = $epByCode[$_]; [ordered]@{ code = $e.code; method = $e.method; route = $e.route; summary = $e.summary } } else { [ordered]@{ code = $_; missing = $true } } })
        $meta = [ordered]@{ code = $pg.code; parent = $pg.parent; kind = $pg.kind; route = $pg.route; titleEn = $pg.titleEn; titleEs = $pg.titleEs; purposeEn = $pg.purposeEn; purposeEs = $(if ($pg.Contains('purposeEs')) { $pg['purposeEs'] } else { $null }); sourceFeatureId = $pg.sourceFeatureId; sortOrder = $pg.sortOrder; related = $(if ($pg.Contains('related')) { @($pg['related']) } else { @() }) }
        $parts = [ordered]@{ meta = (Get-ContentHash $meta 12); fields = (Get-ContentHash $fields 12); actions = (Get-ContentHash $actions 12); endpoints = (Get-ContentHash $epRecords 12); files = (Get-ContentHash $files 12) }
        $pages.Add([ordered]@{
            code = [string]$pg.code; kind = [int]$pg.kind; route = $pg.route; title = [string]$pg.titleEn; parent = $pg.parent; sourceFeatureId = $pg.sourceFeatureId
            counts = [ordered]@{ fields = $fields.Count; actions = $actions.Count; endpoints = $epCodes.Count; files = $files.Count }
            parts = $parts; hash = (Get-ContentHash $parts)
        })
    }
    $endpoints = New-Object System.Collections.Generic.List[object]
    foreach ($e in (Get-OrdinalSorted $Cat.Endpoints 'code')) {
        $endpoints.Add([ordered]@{ code = [string]$e.code; hash = (Get-ContentHash ([ordered]@{ method = $e.method; route = $e.route; summary = $e.summary }) 12) })
    }
    $termRecords = @((Get-OrdinalSorted $Cat.Terms 'termEn') | ForEach-Object { [ordered]@{ termEn = $_.termEn; meaningEn = $_.meaningEn } })
    $s = $Cat.Stats
    return [ordered]@{
        schema = 1; portal = $P
        totals = [ordered]@{ pages = [int]$s.Pages; modules = [int]$s.Modules; fields = [int]$s.Fields; actions = [int]$s.Actions; endpoints = $Cat.Endpoints.Count; fileRules = [int]$s.FileRules; terms = $Cat.Terms.Count }
        terms = [ordered]@{ count = $Cat.Terms.Count; hash = (Get-ContentHash $termRecords 12) }
        endpoints = $endpoints.ToArray()
        pages = $pages.ToArray()
    }
}

# ==== pack report (offline) =====================================================================================================================================================

# The text of one catalog page pack, laid out like AIAssistant.usp_Knowledge_RenderPacks (script 017): P line (route, titles, menu path, purpose), then F, A, X, L lines, joined by LF, a part with
# no lines left out. Text that goes into a pack has | replaced by / and line breaks by a space (what the upsert does). Only an estimate source: the database stays the one that renders the stored pack.
function Get-PackLineText($Value) {
    if ($null -eq $Value) { return '' }
    if ($Value -is [bool]) { return $(if ($Value) { '1' } else { '0' }) }
    return ([string]$Value -replace '[\r\n]+', ' ').Replace('|', '/')
}
# The value of a key of a catalog record, or $null when the record has no such key.
function Get-OptionalKey($Record, [string]$Key) { if ($Record.Contains($Key)) { return $Record[$Key] }; return $null }
function Get-PagePackText($Page, $ByCode, $EndpointByCode) {
    $path = New-Object System.Collections.Generic.List[string]
    $up = $Page.parent; $depth = 0
    while ($up -and $ByCode.ContainsKey([string]$up) -and $depth -lt 8) { $a = $ByCode[[string]$up]; $path.Insert(0, [string]$a.titleEn); $up = $a.parent; $depth++ }
    $route = if ($Page.route) { [string]$Page.route } else { '-' }
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('P|' + (Get-PackLineText $route) + '|' + (Get-PackLineText $Page.titleEn) + '|' + (Get-PackLineText $Page.titleEs) + '|' + (Get-PackLineText ($path -join '>')) + '|' + (Get-PackLineText $Page.purposeEn))
    if ($Page.Contains('fields')) {
        foreach ($f in ($Page['fields'] | Sort-Object { [int]$_.sortOrder }, { [string]$_.code })) {
            $pattern = if ($f.Contains('pattern') -and $f['pattern']) { '|' + (Get-PackLineText $f['pattern']) } else { '' }
            $lines.Add('F|' + (Get-PackLineText $f.labelEn) + '|' + (Get-PackLineText $f.type) + '|' + $(if ($f.required) { 'r' } else { 'o' }) + '|' + (Get-PackLineText $f.maxLength) + '|' + (Get-PackLineText $f.sensitivity) + $pattern)
        }
    }
    $actionByCode = @{}
    if ($Page.Contains('actions')) {
        foreach ($ac in ($Page['actions'] | Sort-Object { [int]$_.sortOrder }, { [string]$_.code })) {
            $actionByCode[[string]$ac.code] = $ac
            $ep = if ($ac.endpoint -and $EndpointByCode.ContainsKey([string]$ac.endpoint)) { $EndpointByCode[[string]$ac.endpoint] } else { $null }
            $epText = if ($ep) { (Get-PackLineText $ep.method) + ' ' + (Get-PackLineText $ep.route) } else { '-' }
            $flag = if ($ac.destructive) { 'CD' } elseif ($ac.confirm) { 'C' } else { '-' }
            $desc = if ($ac.descriptionEn) { '|' + (Get-PackLineText $ac.descriptionEn) } else { '' }
            $lines.Add('A|' + (Get-PackLineText $ac.code) + '|' + (Get-PackLineText $ac.titleEn) + '|' + (Get-PackLineText $ac.verb) + '|' + $(if ([int]$ac.right -eq 2) { 'W' } else { 'R' }) + '|' + (Get-PackLineText $ac.risk) + '|' + $flag + '|' + $epText + $desc)
        }
    }
    if ($Page.Contains('files')) {
        foreach ($z in ($Page['files'] | Sort-Object { $a = Get-OptionalKey $_ 'action'; if ($a -and $actionByCode.ContainsKey([string]$a)) { [int]$actionByCode[[string]$a].sortOrder } else { -1 } }, { [string]$_.code })) {
            $za = Get-OptionalKey $z 'action'
            $lines.Add('X|' + $(if ($za) { Get-PackLineText $za } else { '*' }) + '|' + (Get-PackLineText $z.kind) + '|' + (Get-PackLineText $z.extensions) + '|' + (Get-PackLineText $z.maxMb) + '|' + $(if ($z.required) { 'r' } else { 'o' }) + '|' + (Get-PackLineText $z.maxCount))
        }
    }
    if ($Page.Contains('related')) {
        foreach ($r in $Page['related']) { $tp = $ByCode[[string]$r]; $lines.Add('L|' + $(if ($tp -and $tp.route) { Get-PackLineText $tp.route } else { Get-PackLineText $r }) + '|' + $(if ($tp) { Get-PackLineText $tp.titleEn } else { '' })) }
    }
    return ($lines -join "`n")
}

# One record per menu page (a page with a route): route, characters of the pack and its estimated tokens (the PackTokenEstimate rule: (characters + 3) / 4).
function Get-PackSizes($Cat) {
    $byCode = @{}; foreach ($pg in $Cat.Pages) { $byCode[[string]$pg.code] = $pg }
    $epByCode = @{}; foreach ($e in $Cat.Endpoints) { $epByCode[[string]$e.code] = $e }
    $out = New-Object System.Collections.Generic.List[object]
    foreach ($pg in $Cat.Pages) {
        if (-not $pg.route) { continue }
        $text = Get-PagePackText $pg $byCode $epByCode
        $out.Add([pscustomobject]@{ Route = [string]$pg.route; Chars = $text.Length; Tokens = [int][math]::Floor(($text.Length + 3) / 4); Text = $text })
    }
    return , $out.ToArray()
}

# Keeps a pack within about $Max characters by thinning the ACTION lines of the pages that exceed it (fields, menu path, buttons and row menu are never cut): first the notes of the change actions get
# shorter, then they go, then the read actions go down to two and then to none. A page whose fields alone are over the limit stays over it (it is listed by the pack report).
function Limit-PackSize($Cat, [int]$Max) {
    $byCode = @{}; foreach ($pg in $Cat.Pages) { $byCode[[string]$pg.code] = $pg }
    $epByCode = @{}; foreach ($e in $Cat.Endpoints) { $epByCode[[string]$e.code] = $e }
    foreach ($pg in $Cat.Pages) {
        if (-not $pg.route -or -not $pg.Contains('actions') -or $pg['actions'].Count -eq 0) { continue }
        $len = (Get-PagePackText $pg $byCode $epByCode).Length
        if ($len -le $Max) { continue }
        foreach ($step in 1..4) {
            $list = New-Object System.Collections.Generic.List[object]; $reads = 0
            foreach ($a in $pg['actions']) {
                if ($a.verb -eq 'read') {
                    if ($step -eq 3 -and $reads -ge 2) { continue }
                    if ($step -eq 4) { continue }
                    $reads++
                }
                if ($step -eq 1 -and $a.descriptionEn) { $a['descriptionEn'] = Get-ShortNote ([string]$a.descriptionEn) 60 }
                if ($step -ge 2) { $a['descriptionEn'] = $null }
                $list.Add($a)
            }
            $n = 1; foreach ($a in $list) { $a['sortOrder'] = $n; $n++ }
            $pg['actions'] = $list.ToArray()
            if ((Get-PagePackText $pg $byCode $epByCode).Length -le $Max) { break }
        }
    }
}

# The value at a percentile (nearest rank) of a sorted list of integers.
function Get-Percentile([int[]]$Sorted, [double]$P) {
    if ($Sorted.Count -eq 0) { return 0 }
    $i = [int][math]::Ceiling($P * $Sorted.Count) - 1
    return $Sorted[[math]::Max(0, [math]::Min($i, $Sorted.Count - 1))]
}
# ==== load into a Draft =========================================================================================================================================================

function Invoke-Knowledge($Cn, [hashtable]$Params) {
    $cmd = $Cn.CreateCommand(); $cmd.CommandType = [System.Data.CommandType]::StoredProcedure; $cmd.CommandText = 'AIAssistant.usp_Knowledge_Manage'; $cmd.CommandTimeout = 300
    foreach ($k in $Params.Keys) {
        $v = $Params[$k]
        if ($k -eq 'Json') { $p = $cmd.Parameters.Add('@Json', [System.Data.SqlDbType]::NVarChar, -1); $p.Value = $v; continue }
        if ($null -eq $v) { $v = [DBNull]::Value }
        [void]$cmd.Parameters.AddWithValue("@$k", $v)
    }
    $ds = New-Object System.Data.DataSet
    $ad = New-Object System.Data.SqlClient.SqlDataAdapter $cmd
    [void]$ad.Fill($ds)
    return , $ds.Tables
}

function Get-DraftHash($Cn, [int]$VersionId) {
    $sb = New-Object System.Text.StringBuilder
    $q = @(
        "SELECT CONCAT(Code, '=', CONVERT(varchar(64), ContentHash, 2)) FROM AIAssistant.KnowledgePage WHERE VersionId = $VersionId ORDER BY Code",
        "SELECT CONCAT(TermEn, '=', CONVERT(varchar(64), ContentHash, 2)) FROM AIAssistant.KnowledgeTerm WHERE VersionId = $VersionId ORDER BY TermEn",
        "SELECT CONCAT(Code, '=', HttpMethod, Route, Summary, ProcedureName, ProcedureActionId) FROM AIAssistant.KnowledgeEndpoint WHERE VersionId = $VersionId ORDER BY Code")
    foreach ($s in $q) { $cmd = $Cn.CreateCommand(); $cmd.CommandText = $s; $rd = $cmd.ExecuteReader(); while ($rd.Read()) { [void]$sb.Append($rd.GetString(0)).Append("`n") }; $rd.Close() }
    $sha = [System.Security.Cryptography.SHA256]::Create()
    return ([BitConverter]::ToString($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($sb.ToString()))) -replace '-', '')
}

function Invoke-LoadDraft([string]$Srv, [string]$Db, [string]$P, [string]$Label, [string]$PagesJson, [string]$EndpointsJson, [string]$TermsJson) {
    $cn = New-Object System.Data.SqlClient.SqlConnection (Get-ConnectionString $Srv $Db)
    $cn.Open()
    try {
        $portal = $P.ToLowerInvariant()
        $v = (Invoke-Knowledge $cn @{ ActionId = 1; PortalCode = $portal; BuildLabel = $Label; UserId = $null })[0].Rows[0]
        $versionId = [int]$v.Id
        if ($versionId -eq -2) { $versionId = [int]$v.ExistingDraftId; Write-Host "Reusing the open Draft $versionId of portal '$portal'." }
        elseif ($versionId -lt 0) { throw "ActionId 1 refused: portal '$portal' does not exist or is not active (Id $versionId)." }
        else { Write-Host "Created Draft $versionId (version $($v.VersionNumber)) of portal '$portal'." }

        $before = $null
        if ($v.ExistingDraftId -isnot [DBNull] -and [int]$v.Id -eq -2) { $before = Get-DraftHash $cn $versionId }
        $e = (Invoke-Knowledge $cn @{ ActionId = 4; VersionId = $versionId; Json = $EndpointsJson; ReplaceAll = 1 })[0].Rows[0]
        if ([int]$e.RowsAffected -lt 0) { throw "ActionId 4 failed: $($e.RowsAffected)" }
        $pg = (Invoke-Knowledge $cn @{ ActionId = 2; VersionId = $versionId; Json = $PagesJson; ReplaceAll = 1 })[0].Rows[0]
        if ([int]$pg.RowsAffected -lt 0) { throw "ActionId 2 failed: $($pg.RowsAffected)" }
        $t = (Invoke-Knowledge $cn @{ ActionId = 5; VersionId = $versionId; Json = $TermsJson; ReplaceAll = 1 })[0].Rows[0]
        if ([int]$t.RowsAffected -lt 0) { throw "ActionId 5 failed: $($t.RowsAffected)" }
        $r = (Invoke-Knowledge $cn @{ ActionId = 6; VersionId = $versionId })[0].Rows[0]
        Write-Host ("Upserted: endpoints {0}; pages {1} (fields {2}, actions {3}, file rules {4}, relations {5}, pages removed {6}); terms {7}; packs rendered {8}." -f $e.RowsAffected, $pg.RowsAffected, $pg.FieldsWritten, $pg.ActionsWritten, $pg.FileRulesWritten, $pg.RelationsWritten, $pg.PagesRemoved, $t.RowsAffected, $r.RowsAffected)
        $diff = Invoke-Knowledge $cn @{ ActionId = 7; VersionId = $versionId; PageNumber = 1; PageSize = 10 }
        $s = $diff[0].Rows[0]
        Write-Host ("Diff against the Published version ({0}): pages added {1}, changed {2}, removed {3}, unchanged {4}; terms added {5}, changed {6}, removed {7}; changed pages listed {8}." -f $(if ($s.PublishedVersionId -is [DBNull]) { 'none' } else { $s.PublishedVersionId }), $s.PagesAdded, $s.PagesChanged, $s.PagesRemoved, $s.PagesUnchanged, $s.TermsAdded, $s.TermsChanged, $s.TermsRemoved, $diff[2].Rows[0].TotalCount)
        $hash = Get-DraftHash $cn $versionId
        Write-Host "Draft content hash: $hash"
        if ($null -ne $before) { if ($before -eq $hash) { Write-Host 'No changes: the Draft is identical to what it held before this run (same content hash).' } else { Write-Host 'The Draft changed in this run (the content hash differs from the previous one).' } }
        Write-Host 'Not published: publishing is a staff decision in the Acutis UI.'
        return [pscustomobject]@{ VersionId = $versionId; Hash = $hash }
    } finally { $cn.Close() }
}

# ==== MAIN ======================================================================================================================================================================
if ($MyInvocation.InvocationName -ne '.') {
    $root = if ($RepoRoot) { $RepoRoot } else { Split-Path -Parent (Split-Path -Parent $PSScriptRoot) }
    $root = (Resolve-Path -LiteralPath $root).Path.TrimEnd('\')
    if ($Load -and $DryRun) { throw 'Use either -DryRun or -Load, not both.' }
    if (-not $Load) { $DryRun = $true }
    if ($Load) {
        if ([string]::IsNullOrWhiteSpace($Server) -or [string]::IsNullOrWhiteSpace($Database)) { throw '-Load needs -Server and -Database (there is no default server).' }
        if ($Database -notlike '*_scratch' -and -not $AllowNonScratch) { throw "Refusing to load into '$Database': the database name must end in _scratch (or pass -AllowNonScratch on purpose)." }
    }
    if (-not $OutDir) { $OutDir = Join-Path ([System.IO.Path]::GetTempPath()) ("ai-knowledge-" + $Portal.ToLowerInvariant()) }
    $outFull = [System.IO.Path]::GetFullPath($OutDir).TrimEnd('\')
    if ($outFull.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) { throw "-OutDir must be outside the repository ($root)." }
    New-Item -ItemType Directory -Force -Path $outFull | Out-Null
    if (-not $BuildLabel) {
        $BuildLabel = 'extractor'
        try { $sha = (& git -C $root rev-parse --short HEAD 2>$null); if ($sha) { $BuildLabel = "extractor $sha" } } catch { $BuildLabel = 'extractor' }
    }
    $NoteMax = 110   # characters of the Swagger description kept as the note of a change action (a read action carries none: its title and route say it)

    Write-Host "== Portal $Portal ($(if ($Load) { 'LOAD into ' + $Server + ' / ' + $Database } else { 'dry run' }))"
    # 1 menu
    $menu = if ($MenuDatabase) { Get-MenuFromDatabase $(if ($MenuServer) { $MenuServer } else { $Server }) $MenuDatabase $Portal } else { Get-MenuFromScripts $root $Portal }
    # 2 + 5 frontend
    $fe = Get-FrontendIndex $root $Portal
    # 3 backend
    $be = Get-BackendIndex $root $Portal
    # 4 messages
    $msg = Get-MessageTerms $root $Portal
    $cur = Read-Curation (Join-Path $root ("scripts\ai-knowledge\curation\" + $Portal.ToLowerInvariant() + ".json"))
    $cat = New-Catalog $root $Portal $menu $fe $be $msg $NoteMax $cur
    Limit-PackSize $cat 3000
    $cross = Get-CrossCheck $root $Portal $cat $be

    $pagesJson = ConvertTo-Json -InputObject $cat.Pages.ToArray() -Depth 8 -Compress
    $endpointsJson = ConvertTo-Json -InputObject $cat.Endpoints.ToArray() -Depth 6 -Compress
    $termsJson = ConvertTo-Json -InputObject $cat.Terms.ToArray() -Depth 4 -Compress
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText((Join-Path $outFull 'pages.json'), $pagesJson, $utf8)
    [System.IO.File]::WriteAllText((Join-Path $outFull 'endpoints.json'), $endpointsJson, $utf8)
    [System.IO.File]::WriteAllText((Join-Path $outFull 'terms.json'), $termsJson, $utf8)
    $snapshotFile = $null
    if ($WriteSnapshot) {
        if (-not $SnapshotDir) { $SnapshotDir = Join-Path $root 'scripts\ai-knowledge\snapshots' }
        New-Item -ItemType Directory -Force -Path $SnapshotDir | Out-Null
        $snapshotFile = Join-Path (Resolve-Path -LiteralPath $SnapshotDir).Path ($Portal.ToLowerInvariant() + '.json')
        [System.IO.File]::WriteAllText($snapshotFile, ((ConvertTo-StableJson (New-Snapshot $Portal $cat) 2) + "`n"), $utf8)
    }

    $s = $cat.Stats
    Write-Host ''
    Write-Host 'Sources'
    Write-Host ("  1 menu      : {0} rows from {1}; {2} active; {3} modules, {4} pages{5}" -f $menu.Rows.Count, $(if ($MenuDatabase) { "$MenuDatabase.$Portal.ModuleFeature" } else { 'Source/Database/2.Script (replayed)' }), @($menu.Rows | Where-Object { $_.IsActive -eq 1 }).Count, $s.Modules, $s.Pages, $(if ($menu.Warnings.Count -gt 0) { "; $($menu.Warnings.Count) unreadable statement(s)" } else { '' }))
    Write-Host ("  2 frontend  : {0} files read; fields {1} on {2} pages; {3} dynamic labels skipped; {4} max lengths unresolved" -f $fe.Files.Count, $s.Fields, $s.PagesWithFields, $cat.Gaps.DynamicLabelsSkipped, $cat.Gaps.UnresolvedLimits)
    Write-Host ("  3 backend   : {0} controllers, {1} endpoints ({2} without page), {3} actions on {4} pages; {5} unresolved Swagger constants" -f $be.Controllers.Count, $cat.Endpoints.Count, $cat.Gaps.EndpointsWithoutPage.Count, $s.Actions, $s.PagesWithActions, $be.Unresolved.Count)
    Write-Host ("  4 messages  : {0} terms from {1} ({2} skipped: placeholders or longer than 200 characters)" -f $cat.Terms.Count, ($msg.Files -join ', '), $msg.Skipped)
    Write-Host ("  5 files     : {0} file rules" -f $s.FileRules)
    Write-Host ''
    Write-Host ("Totals: pages {0}, modules {1}, fields {2}, actions {3}, endpoints {4}, file rules {5}, terms {6}" -f $s.Pages, $s.Modules, $s.Fields, $s.Actions, $cat.Endpoints.Count, $s.FileRules, $cat.Terms.Count)
    Write-Host 'Per page (route: fields / actions / file rules / described):'
    foreach ($p in $cat.PerPage) { Write-Host ("  {0,-34} {1,3} / {2,3} / {3,2} / {4}" -f $p.Route, $p.Fields, $p.Actions, $p.Files, $(if ($p.Described) { 'yes' } else { 'no' })) }
    Write-Host ''
    $cv = @($cat.Coverage); $cvMenu = @($cv | Where-Object { -not $_.Sub })
    Write-Host 'Coverage (strict)'
    Write-Host ('  routes in the app {0} (parsed; {1} not parsed): menu pages {2}, sub-pages {3}, Coming Soon placeholders {4}' -f $cat.RouteCount, $cat.Gaps.RoutesNotParsed, $cvMenu.Count, ($cv.Count - $cvMenu.Count), $cat.Gaps.PlaceholderPages.Count)
    Write-Host ('  pages with a purpose text {0} of {1} (curated {2}); thin (strict) {3}' -f @($cv | Where-Object { $_.Purpose }).Count, $cv.Count, @($cv | Where-Object { $_.Curated }).Count, @($cv | Where-Object { $_.Thin }).Count)
    Write-Host ('  fields {0}: required {1}, with a limit or pattern {2}, matched to an API rule {3}; API rules: required taken from the API {4}, maximum length taken {5}, length differs {6}, no API rule {7}' -f $s.Fields, @($cv | ForEach-Object { $_.FieldsRequired } | Measure-Object -Sum).Sum, @($cv | ForEach-Object { $_.FieldsWithLimit } | Measure-Object -Sum).Sum, $cat.Api.Matched, $cat.Api.RequiredFromApi, $cat.Api.MaxFromApi, $cat.Api.MaxDiffers, $cat.Api.NoBackendRule)
    Write-Host ('  actions {0} on {1} pages; endpoints in the API {2}, attached to a page {3}, without a page {4}, without a summary {5}' -f $s.Actions, $s.PagesWithActions, $cat.Endpoints.Count, ($cat.Endpoints.Count - $cat.Gaps.EndpointsWithoutPage.Count), $cat.Gaps.EndpointsWithoutPage.Count, $cat.Gaps.EndpointsWithoutSummary.Count)
    Write-Host ('  Spanish: page titles {0} of {1}, purpose texts {2} of {1}; text fields with no limit known {3}' -f @($cv | Where-Object { $_.TitleEs }).Count, $cv.Count, @($cv | Where-Object { $_.PurposeEs }).Count, @($cv | ForEach-Object { $_.TextNoLimit } | Measure-Object -Sum).Sum)
    foreach ($c in ($cv | Where-Object { $_.Thin })) { Write-Host ('      THIN {0} ({1}): {2}' -f $c.Route, $c.Title, $c.Reasons) }
    foreach ($n in $cat.Api.Notes) { Write-Host ('      API NOTE {0}' -f $n) }
    [System.IO.File]::WriteAllText((Join-Path $outFull 'coverage.json'), (ConvertTo-Json -InputObject $cv -Depth 4), $utf8)
    Write-Host ''
    Write-Host 'Gaps'
    foreach ($k in 'PagesWithoutDescription', 'PagesNotCurated', 'PagesWithoutEndpoint', 'EndpointsWithoutPage', 'PagesWithoutFrontend', 'PlaceholderPages', 'EndpointsWithoutSummary', 'FeaturesWithoutMenuPage') {
        $list = @($cat.Gaps[$k]); Write-Host ("  {0}: {1}" -f $k, $list.Count)
        foreach ($i in $list) { Write-Host "      $i" }
    }
    foreach ($w in $menu.Warnings) { Write-Host "  menu warning: $w" }
    foreach ($w in $be.Unresolved) { Write-Host "  swagger warning: $w" }
    Write-Host 'Cross-check with .claude/architecture (read only)'
    foreach ($k in $cross.Keys) { $v = $cross[$k]; if ($v -is [array]) { Write-Host ("  {0}: {1}" -f $k, $v.Count); foreach ($i in ($v | Select-Object -First 12)) { Write-Host "      $i" } } else { Write-Host ("  {0}: {1}" -f $k, $v) } }
    if ($PackReport) {
        $sizes = Get-PackSizes $cat
        Write-Host ''
        Write-Host 'Pack report (offline render of the page packs; PACK|route|characters|estimated tokens)'
        foreach ($z in $sizes) { Write-Host ('PACK|{0}|{1}|{2}' -f $z.Route, $z.Chars, $z.Tokens) }
        [System.IO.File]::WriteAllText((Join-Path $outFull 'packs.txt'), (($sizes | ForEach-Object { '=== ' + $_.Route + "`n" + $_.Text }) -join "`n") + "`n", $utf8)
        $tok = @($sizes | ForEach-Object { [int]$_.Tokens } | Sort-Object)
        Write-Host ('Pack tokens over {0} pages: min {1}, median {2}, p90 {3}, max {4}' -f $tok.Count, (Get-Percentile $tok 0), (Get-Percentile $tok 0.5), (Get-Percentile $tok 0.9), (Get-Percentile $tok 1))
    }
    Write-Host ''
    Write-Host "JSON written to $outFull (pages.json, endpoints.json, terms.json)"
    if ($snapshotFile) { Write-Host "Drift snapshot written to $snapshotFile" }

    if ($Load) {
        Write-Host ''
        $res = Invoke-LoadDraft $Server $Database $Portal $BuildLabel $pagesJson $endpointsJson $termsJson
        [System.IO.File]::WriteAllText((Join-Path $outFull 'draft-hash.txt'), $res.Hash, $utf8)
    }
}
