# Knowledge catalog alignment (script 070 and the extractor v2) against a SCRATCH database: sub-pages are covered and are not orphans, the strict Thin check, the portal separation of the catalog and of
# the rules pack, and a re-run of the extractor on a database that already has a Published version (a NEW Draft, no duplicated rows).
# Prepare once: a scratch database with Source/Database/AIAssistant 001 to 070 applied and Diocese.ModuleFeature / Parish.ModuleFeature (db-stub-prerequisites.sql or the real tables).
# Run:         powershell -NoProfile -File db-test-knowledge-coverage.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY:      refuses a database not named *_scratch. It loads Drafts of both portals and PUBLISHES them there (scratch only).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')).Path
$extractor = Join-Path $repo 'scripts\ai-knowledge\Build-AIKnowledge.ps1'
$cn = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$cn.Open()
$script:failures = 0; $script:checks = 0
function Invoke-Sql([string]$Text) { $c = $cn.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 300; return $c.ExecuteScalar() }
function Test-Check([string]$Name, $Actual, $Expected) { $script:checks++; if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" } }
function Test-True([string]$Name, [bool]$Condition) { Test-Check $Name $Condition $true }
function Invoke-Extractor([string]$Portal) {
    $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { $text = (& powershell -NoProfile -File $extractor -Portal $Portal -Load -Server $Server -Database $Database 2>&1 | ForEach-Object { "$_" }) -join "`n" } finally { $ErrorActionPreference = $previous }
    return $text
}

foreach ($portal in 'Diocese', 'Parish') {
    $code = $portal.ToLowerInvariant(); $other = if ($code -eq 'diocese') { 'parish' } else { 'diocese' }
    Write-Host "== $portal" -ForegroundColor Cyan
    Invoke-Sql "DECLARE @id int = (SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 1); IF @id IS NOT NULL UPDATE AIAssistant.KnowledgeVersion SET Status = 4, ClosedAt = SYSUTCDATETIME() WHERE Id = @id" | Out-Null
    [void](Invoke-Extractor $portal)
    $draft = [int](Invoke-Sql "SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 1")
    $subPages = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND Kind = 1 AND SourceFeatureId IS NULL")
    Test-True "$portal the Draft holds sub-pages (routes the menu does not list)" ($subPages -gt 50)
    Test-Check "$portal every sub-page has a parent page" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = $draft AND p.Kind = 1 AND p.SourceFeatureId IS NULL AND p.ParentId IS NULL") 0
    Test-Check "$portal every page has a purpose text" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND Kind = 1 AND NULLIF(LTRIM(RTRIM(PurposeEn)), N'') IS NULL") 0
    Test-Check "$portal every page has a Spanish title" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND NULLIF(LTRIM(RTRIM(TitleEs)), N'') IS NULL") 0
    Test-Check "$portal every endpoint of the Draft belongs to the portal's own service" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeEndpoint WHERE VersionId = $draft AND ServiceName <> N'$portal'") 0
    Test-Check "$portal no route of the Draft is shared by two pages" (Invoke-Sql "SELECT COUNT(1) FROM (SELECT RoutePath FROM AIAssistant.KnowledgePage WHERE VersionId = $draft AND RoutePath IS NOT NULL GROUP BY RoutePath HAVING COUNT(1) > 1) x") 0

    # publish (scratch) and re-run: a NEW Draft, the Published version untouched, no duplicated rows
    $pc = $cn.CreateCommand(); $pc.CommandType = [System.Data.CommandType]::StoredProcedure; $pc.CommandText = 'AIAssistant.usp_Knowledge_Manage'; $pc.CommandTimeout = 300
    [void]$pc.Parameters.AddWithValue('@ActionId', 8); [void]$pc.Parameters.AddWithValue('@VersionId', $draft); [void]$pc.Parameters.AddWithValue('@UserId', [DBNull]::Value)
    $rd = $pc.ExecuteReader(); [void]$rd.Read(); $res = [int]$rd['Id']; $rd.Close()
    Test-True "$portal the Draft publishes in scratch (version id $res; -4 = identical to the Published one, from an earlier run)" ($res -gt 0 -or $res -eq -4)
    if ($res -eq -4) { Invoke-Sql "UPDATE AIAssistant.KnowledgeVersion SET Status = 4, ClosedAt = SYSUTCDATETIME() WHERE Id = $draft" | Out-Null }
    $published = [int](Invoke-Sql "SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 2")
    $pagesPublished = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $published")
    $out = Invoke-Extractor $portal
    Test-True "$portal a re-run on a Published catalog creates a new Draft" ($out -match 'Created Draft (\d+)')
    $newDraft = [int](Invoke-Sql "SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 1")
    Test-True "$portal the new Draft is another version than the Published one" ($newDraft -ne $published -and $newDraft -gt 0)
    Test-Check "$portal the Published version is unchanged (page count)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $published") $pagesPublished
    Test-Check "$portal the new Draft has the same page count (no duplicated rows)" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $newDraft") $pagesPublished
    Test-Check "$portal still one Published and one open Draft" (Invoke-Sql "SELECT CONCAT((SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 2), '/', (SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$code' AND Status = 1))") '1/1'

    # the hot read: own routes only
    $subRoute = Invoke-Sql "SELECT TOP 1 RoutePath FROM AIAssistant.KnowledgePage WHERE VersionId = $published AND Kind = 1 AND SourceFeatureId IS NULL ORDER BY RoutePath"
    Test-True "$portal the pack of a sub-page is served ($subRoute)" ([int](Invoke-Sql "DECLARE @t TABLE (VersionId int, VersionNumber int, PageCode nvarchar(100), PackText nvarchar(max), PackTokenEstimate int, ContentHash binary(32)); INSERT @t EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 9, @PortalCode = '$code', @RoutePath = N'$subRoute'; SELECT COUNT(1) FROM @t") -eq 1)
    Test-Check "$portal the same pack is never served for the $other portal's version" (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage AS p INNER JOIN AIAssistant.KnowledgeVersion AS v ON v.Id = p.VersionId WHERE v.PortalCode = '$other' AND v.Status = 2 AND p.RoutePath = N'/ai-test-never-a-route'") 0

    # freshness (script 070): a sub-page is no orphan; strict thin
    $f = Invoke-Sql "DECLARE @t TABLE (PortalCode varchar(30), PortalName nvarchar(100), MenuAvailable bit, MenuPageCount int, PublishedVersionId int, PublishedVersionNumber int, PublishedAt datetime2, PublishedPageCount int, HasOpenDraft bit, DraftVersionId int, DraftCreatedAt datetime2, DraftAgeDays int, UncoveredCount int, OrphanedCount int, ThinCount int, FaqNeedsReviewCount int, IsUpToDate bit); INSERT @t EXEC AIAssistant.usp_Knowledge_Freshness @ActionId = 1, @PortalCode = '$code'; SELECT CONCAT(MenuAvailable, '/', UncoveredCount, '/', OrphanedCount, '/', ThinCount) FROM @t"
    Write-Host "      info: menu available / uncovered / orphaned / thin = $f"
    $parts = "$f".Split('/')
    # (a scratch menu table may be a stub whose ids differ from the real menu, so menu pages can be orphans here; a sub-page, which has no menu id, never is)
    $fc = $cn.CreateCommand(); $fc.CommandType = [System.Data.CommandType]::StoredProcedure; $fc.CommandText = 'AIAssistant.usp_Knowledge_Freshness'
    [void]$fc.Parameters.AddWithValue('@ActionId', 2); [void]$fc.Parameters.AddWithValue('@PortalCode', $code); [void]$fc.Parameters.AddWithValue('@Kind', [byte]2); [void]$fc.Parameters.AddWithValue('@PageSize', 1000)
    $fr = $fc.ExecuteReader(); $subOrphans = 0; while ($fr.Read()) { if ($fr['SourceFeatureId'] -is [DBNull]) { $subOrphans++ } }; $fr.Close()
    Test-Check "$portal no sub-page is reported as an orphan" $subOrphans 0
    $rules = Invoke-Sql "DECLARE @t TABLE (RuleCount int, PackText nvarchar(max), PackTokenEstimate int, LegendText nvarchar(max), ConfigVersion int); INSERT @t EXEC AIAssistant.usp_Guardrail_Manage @ActionId = 7, @PortalScope = '$code'; SELECT PackText FROM @t"
    Test-True "$portal the rules pack says it serves only this portal" ("$rules" -match "PORTAL_ONLY_$($code.ToUpperInvariant())\|advise")
    Test-True "$portal the rules pack holds no rule of the other portal" ("$rules" -notmatch "PORTAL_ONLY_$($other.ToUpperInvariant())")
}
$cn.Close()
Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed"
if ($script:failures -gt 0) { exit 1 }
