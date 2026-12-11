# Knowledge extractor (scripts/ai-knowledge/Build-AIKnowledge.ps1) checks against a SCRATCH database. The extractor reads the real sources of the repository (menu scripts, frontend modules,
# controllers, message catalogs) and loads one OPEN DRAFT per portal; it never publishes, and neither does this test.
# Prepare once:  a scratch database with Source/Database/AIAssistant/001 to 018 applied (see db-test-knowledge.ps1).
# Run:           powershell -NoProfile -File test-knowledge-extractor.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch] [-Portals Diocese,Parish]
# SAFETY:        refuses any database whose name does not end in "_scratch", and proves that the extractor refuses one too. It only writes the open Draft of the portals it loads (ReplaceAll),
#                so a Draft the staff were editing in that scratch database is overwritten: never point it at a database with real work in it.
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch', [string[]]$Portals = @('Diocese', 'Parish'))
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')).Path
$extractor = Join-Path $repo 'scripts\ai-knowledge\Build-AIKnowledge.ps1'
if (-not (Test-Path -LiteralPath $extractor)) { throw "Extractor not found: $extractor" }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0
function Invoke-Sql([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; return $c.ExecuteScalar() }
function Get-Rows([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $r = $c.ExecuteReader(); $o = @(); while ($r.Read()) { $o += , @($r.GetValue(0)) }; $r.Close(); return $o }
function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-True([string]$Name, [bool]$Condition) { Test-Check $Name $Condition $true }
# Runs the extractor in a child process and returns everything it wrote (output and errors) as one text with the line wraps removed.
function Invoke-Extractor([string[]]$Arguments) {
    $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { $text = (& powershell -NoProfile -File $extractor @Arguments 2>&1 | ForEach-Object { "$_" }) -join "`n" } finally { $ErrorActionPreference = $previous }
    return ($text -replace '\s*\r?\n\s*', ' ')
}

# ---- 1. the extractor refuses a database that is not a scratch one (the guard runs before any connection) ---------------------------------------------------------------------------
$refused = Invoke-Extractor '-Portal', 'Diocese', '-Load', '-Server', $Server, '-Database', 'optionccom_parish'
Test-True 'the extractor refuses a database not named *_scratch' ($refused -match 'must end in _scratch')
$noServer = Invoke-Extractor '-Portal', 'Diocese', '-Load'
Test-True 'the extractor refuses -Load without -Server and -Database (no default server)' ($noServer -match 'needs -Server and -Database')
$inRepo = Invoke-Extractor '-Portal', 'Diocese', '-DryRun', '-OutDir', (Join-Path $repo 'scripts\ai-knowledge\out')
Test-True 'the extractor refuses an -OutDir inside the repository' ($inRepo -match 'outside the repository')

# ---- 2. load each portal twice ---------------------------------------------------------------------------------------------------------------------------------------------------------------
# A value looks like a secret when a key word is ASSIGNED (word = value, or word: "value"), or when it has the shape of a key, bearer token, JWT or connection string. Plain words such as the label
# "Password" or the sentence "Reset password: the token is missing." are texts, not secrets.
$secretPatterns = @('(?i)\bpass(word)?\s*=\s*\S', '(?i)\bpass(word)?"?\s*:\s*["''][^"'']+["'']', '(?i)\bpwd\s*=', '(?i)\bsecret\s*=\s*\S', '(?i)\bsecret"?\s*:\s*["''][^"'']+["'']', '(?i)api[-_ ]?key\s*=\s*\S', '(?i)api[-_ ]?key"?\s*:\s*["''][^"'']+["'']', '\bsk-[A-Za-z0-9_\-]{16,}', '(?i)bearer\s+[A-Za-z0-9._\-]{20,}', 'eyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}', '(?i)(server|data source)=[^;]+;.*(database|initial catalog)=', '(?i)user id\s*=')
foreach ($portal in $Portals) {
    $code = $portal.ToLowerInvariant()
    Write-Host "== $portal" -ForegroundColor Cyan
    $publishedBefore = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 2"
    $out1 = Invoke-Extractor '-Portal', $portal, '-Load', '-Server', $Server, '-Database', $Database
    Test-True "$portal first load ends with the Draft hash" ($out1 -match 'Draft content hash: ([0-9A-F]{64})')
    $hash1 = $Matches[1]
    $out2 = Invoke-Extractor '-Portal', $portal, '-Load', '-Server', $Server, '-Database', $Database
    Test-True "$portal second load ends with the Draft hash" ($out2 -match 'Draft content hash: ([0-9A-F]{64})')
    $hash2 = $Matches[1]
    Test-Check "$portal idempotent: identical content hash on the second run" $hash2 $hash1
    Test-True "$portal idempotent: the second run reports no changes" ($out2 -match 'No changes: the Draft is identical')
    Test-True "$portal the extractor says it did not publish" ($out2 -match 'Not published')
    Test-Check "$portal the extractor published nothing (Published versions unchanged)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 2") $publishedBefore

    $draft = [int](Invoke-Sql "SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 1")
    Test-True "$portal has an open Draft" ($draft -gt 0)
    $counts = @{
        pages     = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND Kind = 1")
        modules   = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND Kind = 0")
        fields    = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeField f INNER JOIN AIAssistant.KnowledgePage p ON p.Id = f.PageId WHERE p.VersionId = $draft")
        actions   = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeAction a INNER JOIN AIAssistant.KnowledgePage p ON p.Id = a.PageId WHERE p.VersionId = $draft")
        endpoints = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeEndpoint WHERE VersionId = $draft")
        files     = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeFileRule x INNER JOIN AIAssistant.KnowledgePage p ON p.Id = x.PageId WHERE p.VersionId = $draft")
        terms     = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeTerm WHERE VersionId = $draft")
    }
    foreach ($k in 'pages', 'modules', 'fields', 'actions', 'endpoints', 'files', 'terms') { Test-True "$portal count of $k > 0 ($($counts[$k]))" ($counts[$k] -gt 0) }
    Test-Check "$portal every page has a rendered pack" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND (PackText IS NULL OR ContentHash IS NULL)") 0
    Test-Check "$portal every route is unique (the hot read index)" (Invoke-Sql "SELECT COUNT(1) FROM (SELECT RoutePath FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND RoutePath IS NOT NULL GROUP BY RoutePath HAVING COUNT(1) > 1) AS d") 0
    Test-Check "$portal every action's endpoint exists (no dangling EndpointCode)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeAction a INNER JOIN AIAssistant.KnowledgePage p ON p.Id = a.PageId WHERE p.VersionId = $draft AND a.EndpointCode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeEndpoint e WHERE e.VersionId = $draft AND e.Code = a.EndpointCode)") 0
    Test-Check "$portal every parent page exists (no dangling ParentCode)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage p WHERE p.VersionId = $draft AND p.ParentCode IS NOT NULL AND p.ParentId IS NULL") 0
    Test-Check "$portal a read action never needs more than it is (no change verb without Write and a confirmation)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeAction a INNER JOIN AIAssistant.KnowledgePage p ON p.Id = a.PageId WHERE p.VersionId = $draft AND a.Verb NOT IN ('read', 'other') AND (a.RequiredRight <> 2 OR a.RequiresConfirmation = 0)") 0
    Test-Check "$portal a deactivate / archive / withdraw / cancel action is never marked destructive" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeAction a INNER JOIN AIAssistant.KnowledgePage p ON p.Id = a.PageId WHERE p.VersionId = $draft AND a.IsDestructive = 1 AND (a.Code LIKE 'Deactivate%' OR a.Code LIKE 'Archive%' OR a.Code LIKE 'Withdraw%' OR a.Code LIKE 'Cancel%')") 0
    Test-Check "$portal no GET endpoint is a change action" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeAction a INNER JOIN AIAssistant.KnowledgePage p ON p.Id = a.PageId INNER JOIN AIAssistant.KnowledgeEndpoint e ON e.VersionId = p.VersionId AND e.Code = a.EndpointCode WHERE p.VersionId = $draft AND e.HttpMethod = 'GET' AND a.Verb <> 'read'") 0

    # ---- 2b. the facts of the screen are in the pack: menu path, buttons and where they lead, row actions, the opener of a sub-page, the form fields ----------------------------------------------------
    # (the pack is rendered by usp_Knowledge_RenderPacks; the facts travel in the purpose text of the P line, so no line kind of the database changed)
    $packOf = { param($route) [string](Invoke-Sql "SELECT PackText FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND RoutePath = N'$route'") }
    $menuProbe = if ($portal -eq 'Diocese') { @{ list = '/vicariates'; add = '/add-vicariate'; edit = '/edit-vicariate'; import = '/import-vicariate' } } else { @{ list = '/members'; add = '/add-member'; edit = '/edit-member'; import = '/import-baptism' } }
    $listPack = & $packOf $menuProbe.list; $addPack = & $packOf $menuProbe.add; $editPack = & $packOf $menuProbe.edit; $importPack = & $packOf $menuProbe.import
    Test-True "$portal list page pack names its menu path (Main Menu > ...)" ($listPack -match 'Menu: Main Menu > .+ > ')
    Test-True "$portal list page pack lists the add button with the route it opens" ($listPack -match ('Buttons: .*Add .*-> ' + [regex]::Escape($menuProbe.add)))
    Test-True "$portal list page pack lists row actions with the edit route or a row click" ($listPack -match ('(Row menu|Clicking a row opens)[^.]*' + [regex]::Escape($menuProbe.edit)))
    Test-True "$portal add form pack says which page and button opens it" ($addPack -match 'Menu: not a menu item\. Open it from .+ with the .+ button')
    Test-True "$portal edit form pack says it is opened from a row of the list" ($editPack -match 'Open it from .+ with .*(row action|row)')
    Test-True "$portal the add and edit forms carry the form fields (F lines)" (([regex]::Matches($addPack, '(?m)^F\|').Count -ge 5) -and ([regex]::Matches($editPack, '(?m)^F\|').Count -ge 5))
    Test-True "$portal the import page pack names the Import button page and its steps or buttons" ($importPack -match 'Open it from .+ with the .*Import' -and ($importPack -match 'Steps: ' -or $importPack -match 'Buttons: .*Upload'))
    Test-Check "$portal no purpose text is longer than its 1000 character column" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND LEN(PurposeEn) > 1000") 0
    Test-Check "$portal every menu page of a Draft (a page with a menu id) states its menu path" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND Kind = 1 AND SourceFeatureId IS NOT NULL AND RoutePath <> N'/' AND PurposeEn NOT LIKE N'%Menu: Main Menu > %'") 0
    Test-Check "$portal every pack of a Draft is within 9000 characters (the largest pack is a page of tabs)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND LEN(PackText) > 9000") 0
    Test-Check "$portal a page that is not available yet keeps the words the page finder looks for" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND PurposeEn LIKE N'%Coming Soon%' AND PurposeEn NOT LIKE N'%not built yet%' AND PurposeEn NOT LIKE N'%not available in the portal yet%' AND PurposeEn NOT LIKE N'%no screen of its own%'") 0
    # ---- 3. no secret in any stored text ---------------------------------------------------------------------------------------------------------------------------------------------------
    $textQuery = @"
SELECT CONCAT_WS(NCHAR(10), p.Code, p.RoutePath, p.TitleEn, p.PurposeEn, p.PackText) FROM AIAssistant.KnowledgePage p WHERE p.VersionId = $draft
UNION ALL SELECT CONCAT_WS(NCHAR(10), f.Code, f.LabelEn, f.PatternText) FROM AIAssistant.KnowledgeField f INNER JOIN AIAssistant.KnowledgePage p ON p.Id = f.PageId WHERE p.VersionId = $draft
UNION ALL SELECT CONCAT_WS(NCHAR(10), a.Code, a.TitleEn, a.DescriptionEn) FROM AIAssistant.KnowledgeAction a INNER JOIN AIAssistant.KnowledgePage p ON p.Id = a.PageId WHERE p.VersionId = $draft
UNION ALL SELECT CONCAT_WS(NCHAR(10), e.Code, e.Route, e.Summary, e.ProcedureName) FROM AIAssistant.KnowledgeEndpoint e WHERE e.VersionId = $draft
UNION ALL SELECT CONCAT_WS(NCHAR(10), x.Code, x.FileKind, x.AllowedExtensions) FROM AIAssistant.KnowledgeFileRule x INNER JOIN AIAssistant.KnowledgePage p ON p.Id = x.PageId WHERE p.VersionId = $draft
UNION ALL SELECT CONCAT_WS(NCHAR(10), t.TermEn, t.TermEs, t.MeaningEn, t.Synonyms) FROM AIAssistant.KnowledgeTerm t WHERE t.VersionId = $draft
"@
    $hits = New-Object System.Collections.Generic.List[string]
    foreach ($row in (Get-Rows $textQuery)) {
        $text = [string]$row[0]
        foreach ($rx in $secretPatterns) { if ([regex]::IsMatch($text, $rx)) { $hits.Add("$rx -> " + $text.Substring(0, [math]::Min(80, $text.Length)).Replace("`n", ' / ')) } }
    }
    Test-Check "$portal no stored text looks like a password, secret, API key (sk-...), bearer or JWT value, or a connection string" $hits.Count 0
    foreach ($h in ($hits | Select-Object -First 5)) { Write-Host "      $h" -ForegroundColor Red }
    $labels = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeField f INNER JOIN AIAssistant.KnowledgePage p ON p.Id = f.PageId WHERE p.VersionId = $draft AND f.LabelEn LIKE '%password%'")
    Write-Host "      info: $labels field labels name a password (labels only, no value)"
    Write-Host ("      info: pack tokens: total {0}, largest {1}" -f (Invoke-Sql "SELECT SUM(PackTokenEstimate) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft"), (Invoke-Sql "SELECT MAX(PackTokenEstimate) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft"))
}

$connection.Close()
Write-Host ""
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
if ($script:failures -gt 0) { exit 1 }
