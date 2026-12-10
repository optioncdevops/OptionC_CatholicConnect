# AIAssistant token savings, stage 3: behaviour checks of script 034 (AIAssistant.usp_Knowledge_Freshness) against a SCRATCH database: every ActionId (summary, detail list), each kind of finding
# (1 uncovered, 2 orphaned with its three reasons, 3 thin with its three reasons), the covered-by-route fallback, the FAQ "needs review" count, a portal with no Published version, a portal whose menu table
# cannot be read, the filters, the paging, the sort whitelist and its unique tie-breaker, and a plan and timing check at volume (400 menu rows and about 7,000 catalog pages per portal, rolled back).
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 028 and 029, 031, 032, 033, 034 with
#                sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aiassistant_scratch -i <script>   (run every script twice). The menu tables Diocese.ModuleFeature and Parish.ModuleFeature are created here as
#                STUBS (the columns the procedure reads) when the database has none, so aiassistant_scratch needs nothing else.
# Run:           powershell -NoProfile -File db-test-knowledge-freshness.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine: it removes its own rows first)
# SAFETY: the script DELETES every knowledge catalog row, the rows of the stub menu tables and the FAQ entries it made, so it refuses any database whose name does not end in "_scratch".
#         Run db-test-chat.ps1 first on a fresh database (it needs catalog rows this harness deletes), and re-run db-test-knowledge.ps1 and db-test-knowledge-admin.ps1 after it (they rebuild their own data).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0
$script:messages = New-Object System.Collections.ArrayList
$connection.add_InfoMessage({ param($src, $e) [void]$script:messages.Add($e.Message) })

function Invoke-Proc([string]$Name, [hashtable]$Params) {
    $command = $connection.CreateCommand()
    $command.CommandType = [System.Data.CommandType]::StoredProcedure
    $command.CommandText = $Name
    $command.CommandTimeout = 300
    foreach ($key in $Params.Keys) {
        $value = $Params[$key]
        if ($null -eq $value) { $value = [DBNull]::Value }
        [void]$command.Parameters.AddWithValue('@' + $key, $value)
    }
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command
    $set = New-Object System.Data.DataSet
    [void]$adapter.Fill($set)
    return , $set.Tables
}
function Invoke-Sql([string]$Text) { $command = $connection.CreateCommand(); $command.CommandText = $Text; $command.CommandTimeout = 600; return $command.ExecuteScalar() }
function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-Throws([string]$Name, [scriptblock]$Block) {
    $script:checks++
    try { & $Block | Out-Null; $script:failures++; Write-Host "FAIL  $Name  (no error)" -ForegroundColor Red } catch { Write-Host "ok    $Name" }
}
function Get-Summary([string]$Portal) { return (Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 1; PortalCode = $Portal })[0].Rows[0] }
function Get-List([hashtable]$Params) { $p = @{ ActionId = 2 }; foreach ($k in $Params.Keys) { $p[$k] = $Params[$k] }; return (Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' $p) }
function Get-Counts($Row) { return "$($Row.UncoveredCount)/$($Row.OrphanedCount)/$($Row.ThinCount)/$($Row.FaqNeedsReviewCount)" }

# ---- stub menu tables (only when the database has none), clean start --------------------------------------------------------------------------------------
foreach ($schema in 'Diocese', 'Parish') {
    [void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'$schema') EXEC (N'CREATE SCHEMA $schema')")
    [void](Invoke-Sql "IF OBJECT_ID(N'$schema.ModuleFeature', N'U') IS NULL CREATE TABLE $schema.ModuleFeature (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL DEFAULT (0), IsActive bit NOT NULL DEFAULT (1))")
    [void](Invoke-Sql "DELETE FROM $schema.ModuleFeature")
}
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqPhrase WHERE FaqId IN (SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'FRESH %')")
[void](Invoke-Sql "UPDATE AIAssistant.QuestionStat SET PromotedFaqId = NULL WHERE PromotedFaqId IN (SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'FRESH %')")
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'FRESH %'")
foreach ($t in 'KnowledgeFileRule', 'KnowledgeRelation', 'KnowledgeAction', 'KnowledgeField') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePage SET ParentId = NULL")
foreach ($t in 'KnowledgePage', 'KnowledgeEndpoint', 'KnowledgeTerm', 'KnowledgeVersion') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePortal SET MenuTable = N'Diocese.ModuleFeature' WHERE Code = 'diocese'")
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePortal SET MenuTable = N'Parish.ModuleFeature' WHERE Code = 'parish'")

# ---- sample data (invented) -------------------------------------------------------------------------------------------------------------------------------
# Diocese menu: 1 group, 2 /parishes, 3 /deaneries, 4 /clergy, 5 /old-page (switched off), 6 /moved-new (route changed), 7 /new-page (no page), 8 / (dashboard), 9 /by-route, 10 /bare.
[void](Invoke-Sql @"
INSERT INTO Diocese.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES
 (1, NULL, N'Administration', 0, NULL, NULL, 1, 1), (2, 1, N'Parishes', 1, N'/parishes', NULL, 2, 1), (3, 1, N'Deaneries', 1, N'/deaneries', NULL, 3, 1), (4, 1, N'Clergy', 1, N'/clergy', NULL, 4, 1),
 (5, 1, N'Old Page', 1, N'/old-page', NULL, 5, 0), (6, 1, N'Moved Page', 1, N'/moved-new', NULL, 6, 1), (7, 1, N'New Page', 1, N'/new-page', NULL, 7, 1), (8, NULL, N'Dashboard', 1, N'/', NULL, 8, 1),
 (9, 1, N'By Route', 1, N'/by-route', NULL, 9, 1), (10, 1, N'Bare Page', 1, N'/bare', NULL, 10, 1);
INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES
 (1, NULL, N'Parish Admin', 0, NULL, NULL, 1, 1), (2, 1, N'Families', 1, N'/families', NULL, 2, 1), (3, 1, N'Sacraments', 1, N'/sacraments', NULL, 3, 1), (4, 1, N'Reports', 1, N'/reports', NULL, 4, 1);
DECLARE @pub int, @draft int;
INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, CreatedAt, PublishedAt) VALUES ('diocese', 3, 2, SYSUTCDATETIME(), SYSUTCDATETIME());
SET @pub = SCOPE_IDENTITY();
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SourceFeatureId, SortOrder) VALUES
 (@pub, N'group-administration', 0, NULL,           N'Administration', N'', NULL,                  1,    1),
 (@pub, N'parishes',             1, N'/parishes',   N'Parishes',       N'', N'Maintains parishes.', 2,    2),
 (@pub, N'deaneries',            1, N'/deaneries',  N'Deaneries',      N'', N'Maintains deaneries.',3,    3),
 (@pub, N'clergy',               1, N'/clergy',     N'Clergy',         N'', NULL,                  4,    4),
 (@pub, N'old-page',             1, N'/old-page',   N'Old Page',       N'', N'An old page.',       5,    5),
 (@pub, N'gone',                 1, N'/gone',       N'Gone Page',      N'', N'A removed page.',    99,   6),
 (@pub, N'moved-old',            1, N'/moved-old',  N'Moved Page',     N'', N'A moved page.',      6,    7),
 (@pub, N'dashboard',            1, N'/',           N'Dashboard',      N'', N'The start page.',    8,    8),
 (@pub, N'ghost',                1, N'/ghost',      N'Ghost',          N'', N'No menu id.',        NULL, 9),
 (@pub, N'by-route',             1, N'/by-route',   N'By Route',       N'', N'Covered by route.',  NULL, 10),
 (@pub, N'bare',                 1, N'/bare',       N'Bare Page',      N'', NULL,                  10,   11);
INSERT INTO AIAssistant.KnowledgeAction (PageId, Code, TitleEn, Verb, RequiredRight, SortOrder)
SELECT p.Id, N'view', N'View', 'read', 1, 1 FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @pub AND p.Code IN (N'parishes', N'clergy', N'old-page', N'gone', N'moved-old', N'dashboard', N'ghost', N'by-route');
INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, CreatedAt) VALUES ('parish', 1, 1, DATEADD(DAY, -5, SYSUTCDATETIME()));
-- an older archived version of the diocese with a page that must never count
INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, CreatedAt) VALUES ('diocese', 2, 3, SYSUTCDATETIME());
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, SourceFeatureId, SortOrder) VALUES (SCOPE_IDENTITY(), N'archived-only', 1, N'/archived-only', N'Archived Only', N'', 77, 1);
"@)
# FAQ: diocese Published version number is 3. A fresh (3), B stale (2), C stale (NULL), D Needs Review by hand (3 status, not counted), E retired (not counted), F parish entry (the parish has no Published version yet).
[void](Invoke-Sql @"
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, KnowledgeVersionNumber) VALUES
 ('diocese', NULL, 'en', N'FRESH A', HASHBYTES('SHA2_256', N'FRESH A'), N'Answer.', 2, 3), ('diocese', NULL, 'en', N'FRESH B', HASHBYTES('SHA2_256', N'FRESH B'), N'Answer.', 2, 2),
 ('diocese', NULL, 'en', N'FRESH C', HASHBYTES('SHA2_256', N'FRESH C'), N'Answer.', 2, NULL), ('diocese', NULL, 'en', N'FRESH D', HASHBYTES('SHA2_256', N'FRESH D'), N'Answer.', 3, 1),
 ('diocese', NULL, 'en', N'FRESH E', HASHBYTES('SHA2_256', N'FRESH E'), N'Answer.', 4, 1), ('parish', NULL, 'en', N'FRESH F', HASHBYTES('SHA2_256', N'FRESH F'), N'Answer.', 2, NULL);
"@)

# ---- 1. ActionId 1: the summary ----------------------------------------------------------------------------------------------------------------------------
$all = (Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 1 })[0]
Test-Check 'summary: one row per ACTIVE portal (diocese and parish; event, congregation, donor, seminary are inactive)' (($all.Rows | ForEach-Object { $_.PortalCode }) -join ',') 'diocese,parish'
Test-Check 'summary: the portal filter returns one row' ((Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 1; PortalCode = 'parish' })[0].Rows.Count) 1
Test-Check 'summary: an inactive portal returns no row' ((Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 1; PortalCode = 'event' })[0].Rows.Count) 0
$d = Get-Summary 'diocese'
Test-Check 'diocese: uncovered / orphaned / thin / FAQ needing review' (Get-Counts $d) '1/4/2/2'
Test-Check 'diocese: the Published version number, its page count (modules and archived pages not counted) and the menu page count' "$($d.PublishedVersionNumber)/$($d.PublishedPageCount)/$($d.MenuPageCount)/$($d.MenuAvailable)" '3/10/8/True'
Test-Check 'diocese: no open Draft' "$($d.HasOpenDraft)/$($d.DraftVersionId -is [DBNull])/$($d.DraftAgeDays -is [DBNull])" 'False/True/True'
Test-Check 'diocese: not up to date' $d.IsUpToDate $false
$p = Get-Summary 'parish'
Test-Check 'parish with no Published version: every menu page is uncovered, nothing is orphaned or thin' (Get-Counts $p) '3/0/0/0'
Test-Check 'parish: no Published version (NULL number, 0 pages); the Draft is open and 5 days old' "$($p.PublishedVersionNumber -is [DBNull])/$($p.PublishedPageCount)/$($p.HasOpenDraft)/$($p.DraftAgeDays)" 'True/0/True/5'
Test-Check 'parish: the FAQ entry of a portal with no Published version is not counted' $p.FaqNeedsReviewCount 0

# ---- 2. ActionId 2: the detail list, each kind ---------------------------------------------------------------------------------------------------------
$u = Get-List @{ PortalCode = 'diocese'; Kind = 1 }
Test-Check 'list uncovered: the one menu page nobody covers (/new-page), with its menu id and KindName' "$($u[0].Rows.Count)/$($u[0].Rows[0].RoutePath)/$($u[0].Rows[0].SourceFeatureId)/$($u[0].Rows[0].KindName)/$($u[1].Rows[0].TotalCount)" '1//new-page/7/Uncovered/1'
$o = Get-List @{ PortalCode = 'diocese'; Kind = 2; SortBy = 'Route' }
Test-Check 'list orphaned: four pages, total 4' "$($o[0].Rows.Count)/$($o[1].Rows[0].TotalCount)" '4/4'
$reason = @{}; foreach ($r in $o[0].Rows) { $reason[$r.RoutePath] = $r.Reason }
Test-Check 'orphaned: a removed menu row' $reason['/gone'] 'The menu row was removed.'
Test-Check 'orphaned: a switched-off menu row' $reason['/old-page'] 'The menu row is switched off.'
Test-Check 'orphaned: a route that changed (the page is found by its menu id, so the new route is NOT also uncovered)' $reason['/moved-old'] 'The menu route changed.'
Test-Check 'orphaned: a page with no menu id and no active menu row on its route' $reason['/ghost'] 'No active menu row has this route.'
Test-Check 'a page with no menu id is covered by its route (not orphaned, not uncovered)' (@($o[0].Rows | Where-Object { $_.RoutePath -eq '/by-route' }).Count) 0
$t = Get-List @{ PortalCode = 'diocese'; Kind = 3; SortBy = 'Route' }
$thin = @{}; foreach ($r in $t[0].Rows) { $thin[$r.RoutePath] = $r.Reason }
Test-Check 'list thin: two pages (script 070: a page with no action is no longer thin)' "$($t[0].Rows.Count)/$($t[1].Rows[0].TotalCount)" '2/2'
Test-Check 'thin: a page with a purpose and no action is not thin (script 070)' $thin['/deaneries'] $null
Test-Check 'thin: no purpose' $thin['/clergy'] 'No purpose text.'
Test-Check 'thin: neither' $thin['/bare'] 'No purpose text.'
$every = Get-List @{ PageSize = 50 }
Test-Check 'list with no filter: all findings of both portals (1 + 4 + 2 diocese, 3 parish uncovered), total 10' "$($every[0].Rows.Count)/$($every[1].Rows[0].TotalCount)" '10/10'
Test-Check 'list: no module and no archived page appears' (@($every[0].Rows | Where-Object { $_.PageTitle -in 'Administration', 'Archived Only' }).Count) 0
Test-Check 'list: RowKey is unique' (@($every[0].Rows | ForEach-Object { $_.RowKey } | Select-Object -Unique).Count) 10
Test-Check 'list: a portal filter keeps only that portal (parish: 3)' (Get-List @{ PortalCode = 'parish' })[1].Rows[0].TotalCount 3

# ---- 3. paging, sorting, tie-breaker ---------------------------------------------------------------------------------------------------------------------
$pg1 = Get-List @{ PageNumber = 1; PageSize = 4 }; $pg2 = Get-List @{ PageNumber = 2; PageSize = 4 }; $pg3 = Get-List @{ PageNumber = 3; PageSize = 4 }
Test-Check 'paging: pages of 4 give 4 / 4 / 2 rows and the same total' "$($pg1[0].Rows.Count)/$($pg2[0].Rows.Count)/$($pg3[0].Rows.Count)/$($pg1[1].Rows[0].TotalCount)/$($pg3[1].Rows[0].TotalCount)" '4/4/2/10/10'
$keys = @($pg1[0].Rows + $pg2[0].Rows + $pg3[0].Rows | ForEach-Object { $_.RowKey })
Test-Check 'paging: no row is repeated or lost across pages' (@($keys | Select-Object -Unique).Count) 10
Test-Check 'sort: the default order is by portal, then kind' (($pg1[0].Rows | Select-Object -First 1).PortalCode) 'diocese'
$byRouteAsc = (Get-List @{ PageSize = 50; SortBy = 'Route' })[0].Rows | ForEach-Object { $_.RoutePath }
$byRouteDesc = (Get-List @{ PageSize = 50; SortBy = 'Route'; SortDescending = 1 })[0].Rows | ForEach-Object { $_.RoutePath }
$ordinal = [string[]]@($byRouteAsc); [array]::Sort($ordinal, [System.StringComparer]::Ordinal)
Test-Check 'sort: Route ascending is ordered' (($byRouteAsc -join '|') -eq ($ordinal -join '|')) $true
$reversed = [string[]]@($byRouteAsc); [array]::Reverse($reversed)
Test-Check 'sort: Route descending is the reverse of Route ascending' (($byRouteDesc -join '|') -eq ($reversed -join '|')) $true
Test-Check 'sort: Kind descending starts with a thin finding' ((Get-List @{ SortBy = 'Kind'; SortDescending = 1 })[0].Rows[0].Kind) 3
Test-Check 'sort: Page, Reason and Portal descending all run' ("$((Get-List @{ SortBy = 'Page'; SortDescending = 1 })[0].Rows.Count)/$((Get-List @{ SortBy = 'Reason' })[0].Rows.Count)/$((Get-List @{ SortBy = 'Portal'; SortDescending = 1 })[0].Rows[0].PortalCode)") '10/10/parish'
$run1 = ((Get-List @{ PageSize = 50; SortBy = 'Kind' })[0].Rows | ForEach-Object { $_.RowKey }) -join ','
$run2 = ((Get-List @{ PageSize = 50; SortBy = 'Kind' })[0].Rows | ForEach-Object { $_.RowKey }) -join ','
Test-Check 'sort: rows that tie on the sort column keep a stable order (the unique tie-breaker)' ($run1 -eq $run2) $true
Test-Check 'sort: an unknown SortBy is not concatenated into SQL (it falls back, no error, no injection)' ((Get-List @{ SortBy = "Kind; DROP TABLE AIAssistant.KnowledgePage" })[1].Rows[0].TotalCount) 10
Test-Check 'a page size above the cap is clamped (200), a page below 1 is 1' "$((Get-List @{ PageSize = 99999 })[0].Rows.Count)/$((Get-List @{ PageNumber = 0; PageSize = 1 })[0].Rows.Count)" '10/1'

# ---- 4. state changes: the summary follows the data -----------------------------------------------------------------------------------------------
# the parish publishes a catalog that covers its whole menu
[void](Invoke-Sql @"
DECLARE @v int;
UPDATE AIAssistant.KnowledgeVersion SET Status = 4 WHERE PortalCode = 'parish' AND Status = 1;
INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, CreatedAt, PublishedAt) VALUES ('parish', 2, 2, SYSUTCDATETIME(), SYSUTCDATETIME());
SET @v = SCOPE_IDENTITY();
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SourceFeatureId, SortOrder) VALUES
 (@v, N'families', 1, N'/families', N'Families', N'', N'Maintains families.', 2, 1), (@v, N'sacraments', 1, N'/sacraments', N'Sacraments', N'', N'Maintains sacraments.', 3, 2),
 (@v, N'reports', 1, N'/reports', N'Reports', N'', N'Shows reports.', 4, 3);
INSERT INTO AIAssistant.KnowledgeAction (PageId, Code, TitleEn, Verb, RequiredRight, SortOrder) SELECT p.Id, N'view', N'View', 'read', 1, 1 FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @v;
"@)
[void](Invoke-Sql "UPDATE AIAssistant.FaqEntry SET KnowledgeVersionNumber = 2 WHERE QuestionText = N'FRESH F'")
$p = Get-Summary 'parish'
Test-Check 'parish after a publish that covers the menu: 0 / 0 / 0 / 0 and up to date' "$(Get-Counts $p)/$($p.IsUpToDate)/$($p.PublishedVersionNumber)/$($p.PublishedPageCount)/$($p.HasOpenDraft)" '0/0/0/0/True/2/3/False'
[void](Invoke-Sql "UPDATE AIAssistant.FaqEntry SET KnowledgeVersionNumber = 1 WHERE QuestionText = N'FRESH F'")
$p = Get-Summary 'parish'
Test-Check 'an Active FAQ entry written against an older version makes the portal need a review' "$($p.FaqNeedsReviewCount)/$($p.IsUpToDate)" '1/False'
[void](Invoke-Sql "UPDATE Parish.ModuleFeature SET IsActive = 0 WHERE Id = 4")
$p = Get-Summary 'parish'
Test-Check 'a menu row switched off after the publish: its page is orphaned, nothing is uncovered' (Get-Counts $p) '0/1/0/1'
[void](Invoke-Sql "UPDATE Parish.ModuleFeature SET IsActive = 1 WHERE Id = 4; INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (5, 1, N'Brand New Page', 1, N'/brand-new', NULL, 5, 1)")
$p = Get-Summary 'parish'
Test-Check 'a new menu page after the publish is uncovered' "$($p.UncoveredCount)/$($p.MenuPageCount)" '1/4'
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePortal SET MenuTable = N'Nowhere.ModuleFeature' WHERE Code = 'parish'")
$p = Get-Summary 'parish'
Test-Check 'a portal whose menu table does not exist: MenuAvailable 0, nothing compared (0 / 0 / 0), never up to date' "$($p.MenuAvailable)/$($p.UncoveredCount)/$($p.OrphanedCount)/$($p.IsUpToDate)" 'False/0/0/False'
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePortal SET MenuTable = NULL WHERE Code = 'parish'")
Test-Check 'a portal with no menu table name behaves the same (MenuAvailable 0)' (Get-Summary 'parish').MenuAvailable $false
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePortal SET MenuTable = N'Parish.ModuleFeature' WHERE Code = 'parish'")
Test-Check 'the menu table name is restored and read again' (Get-Summary 'parish').MenuAvailable $true

# ---- 5. unknown and reserved ActionIds, the read-only guarantee ------------------------------------------------------------------------------------------
Test-Throws 'ActionId 0 ends in THROW' { Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 0 } }
Test-Throws 'ActionId 3 ends in THROW (the procedure has two actions)' { Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 3 } }
Test-Throws 'an unknown ActionId ends in THROW' { Invoke-Proc 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 99 } }
$before = Invoke-Sql "SELECT CONCAT((SELECT COUNT(1) FROM AIAssistant.KnowledgePage), '/', (SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion), '/', (SELECT COUNT(1) FROM AIAssistant.FaqEntry), '/', (SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog))"
[void](Get-Summary $null); [void](Get-List @{ })
Test-Check 'read only: the procedure writes no catalog, FAQ or audit row' (Invoke-Sql "SELECT CONCAT((SELECT COUNT(1) FROM AIAssistant.KnowledgePage), '/', (SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion), '/', (SELECT COUNT(1) FROM AIAssistant.FaqEntry), '/', (SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog))") $before

# ---- 6. plan and timing at volume, in a transaction that is ROLLED BACK ----------------------------------------------------------------------------------
$existingPages = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage")
$existingMenu = [int](Invoke-Sql "SELECT (SELECT COUNT(1) FROM Diocese.ModuleFeature) + (SELECT COUNT(1) FROM Parish.ModuleFeature)")
$transaction = $connection.BeginTransaction()
try {
    $seed = $connection.CreateCommand(); $seed.Transaction = $transaction; $seed.CommandTimeout = 600
    $seed.CommandText = @"
;WITH n AS (SELECT TOP (400) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Diocese.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) SELECT 1000 + i, NULL, CONCAT(N'Perf Page ', i), 1, CONCAT(N'/perf-', i), NULL, i, CASE WHEN i % 20 = 0 THEN 0 ELSE 1 END FROM n;
;WITH n AS (SELECT TOP (400) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) SELECT 1000 + i, NULL, CONCAT(N'Perf Page ', i), 1, CONCAT(N'/perf-', i), NULL, i, 1 FROM n;
-- the Published pages: 300 of the 400 menu rows are covered (some with a moved route), the rest are not; 100 pages have no menu row; half have an action
DECLARE @dp int = (SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'diocese' AND Status = 2), @pp int = (SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'parish' AND Status = 2);
;WITH n AS (SELECT TOP (400) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SourceFeatureId, SortOrder)
SELECT @dp, CONCAT(N'perf-', i), 1, CASE WHEN i % 10 = 0 THEN CONCAT(N'/perf-old-', i) ELSE CONCAT(N'/perf-', i) END, CONCAT(N'Perf Page ', i), N'', CASE WHEN i % 7 = 0 THEN NULL ELSE N'Perf purpose.' END, CASE WHEN i > 300 THEN 5000 + i ELSE 1000 + i END, i + 100 FROM n;
;WITH n AS (SELECT TOP (400) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SourceFeatureId, SortOrder)
SELECT @pp, CONCAT(N'perf-', i), 1, CONCAT(N'/perf-', i), CONCAT(N'Perf Page ', i), N'', N'Perf purpose.', 1000 + i, i + 100 FROM n WHERE i <= 300;
INSERT INTO AIAssistant.KnowledgeAction (PageId, Code, TitleEn, Verb, RequiredRight, SortOrder)
SELECT p.Id, N'view', N'View', 'read', 1, 1 FROM AIAssistant.KnowledgePage AS p WHERE p.Code LIKE N'perf-%' AND p.Id % 2 = 0;
-- archived versions: 20 per portal of 150 pages each (about 6,000 pages that are not Published)
DECLARE @k int = 0;
WHILE @k < 20
BEGIN
    SET @k += 1;
    INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, CreatedAt, ClosedAt) VALUES ('diocese', 100 + @k, 3, SYSUTCDATETIME(), SYSUTCDATETIME()), ('parish', 100 + @k, 3, SYSUTCDATETIME(), SYSUTCDATETIME());
END;
;WITH n AS (SELECT TOP (150) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SourceFeatureId, SortOrder)
SELECT v.Id, CONCAT(N'arch-', i), 1, CONCAT(N'/arch-', i), CONCAT(N'Archived ', i), N'', N'Archived purpose.', 1000 + i, i FROM n CROSS JOIN AIAssistant.KnowledgeVersion AS v WHERE v.VersionNumber > 100;
;WITH n AS (SELECT TOP (2500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, KnowledgeVersionNumber)
SELECT 'diocese', NULL, 'en', CONCAT(N'FRESH perf ', i), HASHBYTES('SHA2_256', CONCAT('fresh perf ', i)), N'A perf answer.', 2, CASE WHEN i % 3 = 0 THEN 3 ELSE 1 END FROM n;
UPDATE STATISTICS AIAssistant.KnowledgePage; UPDATE STATISTICS AIAssistant.KnowledgeAction; UPDATE STATISTICS AIAssistant.FaqEntry;
"@
    [void]$seed.ExecuteNonQuery()
    $count = $connection.CreateCommand(); $count.Transaction = $transaction
    $count.CommandText = "SELECT CONCAT((SELECT COUNT(1) FROM Diocese.ModuleFeature), ' diocese menu rows, ', (SELECT COUNT(1) FROM Parish.ModuleFeature), ' parish menu rows, ', (SELECT COUNT(1) FROM AIAssistant.KnowledgePage), ' catalog pages, ', (SELECT COUNT(1) FROM AIAssistant.FaqEntry), ' FAQ entries')"
    Write-Host "      seeded: $($count.ExecuteScalar())"

    function Invoke-ProcT([string]$Name, [hashtable]$Params) {
        $command = $connection.CreateCommand(); $command.Transaction = $transaction; $command.CommandType = [System.Data.CommandType]::StoredProcedure; $command.CommandText = $Name; $command.CommandTimeout = 300
        foreach ($key in $Params.Keys) { $value = $Params[$key]; if ($null -eq $value) { $value = [DBNull]::Value }; [void]$command.Parameters.AddWithValue('@' + $key, $value) }
        $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command; $set = New-Object System.Data.DataSet; [void]$adapter.Fill($set); return , $set.Tables
    }
    function Measure-CallT([string]$Label, [hashtable]$Params, [int]$MaxMs, [int]$MaxReads) {
        $io = $connection.CreateCommand(); $io.Transaction = $transaction; $io.CommandText = 'SET STATISTICS IO ON'; [void]$io.ExecuteNonQuery()
        $script:messages.Clear()
        $watch = [System.Diagnostics.Stopwatch]::StartNew(); [void](Invoke-ProcT 'AIAssistant.usp_Knowledge_Freshness' $Params); $watch.Stop()
        $io.CommandText = 'SET STATISTICS IO OFF'; [void]$io.ExecuteNonQuery()
        $reads = 0; foreach ($m in $script:messages) { foreach ($h in [regex]::Matches($m, 'logical reads (\d+)')) { $reads += [int]$h.Groups[1].Value } }
        Write-Host ("      {0}: {1} ms, {2} logical reads" -f $Label, $watch.ElapsedMilliseconds, $reads)
        Test-Check "$Label (under $MaxMs ms and $MaxReads logical reads)" ($watch.ElapsedMilliseconds -lt $MaxMs -and $reads -lt $MaxReads) True
    }
    [void](Invoke-ProcT 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 1 })   # warm the plan cache and the buffer pool
    Measure-CallT 'perf: summary of both portals at 800 menu rows and about 7,000 pages' @{ ActionId = 1 } 500 20000
    Measure-CallT 'perf: detail list, first page, no filter' @{ ActionId = 2; PageNumber = 1; PageSize = 20 } 500 20000
    Measure-CallT 'perf: detail list, orphaned only, sorted by Route descending, page 3' @{ ActionId = 2; Kind = 2; SortBy = 'Route'; SortDescending = 1; PageNumber = 3; PageSize = 20 } 500 20000
    Measure-CallT 'perf: detail list of one portal, thin only' @{ ActionId = 2; PortalCode = 'diocese'; Kind = 3; PageNumber = 1; PageSize = 50 } 500 20000
    $big = Invoke-ProcT 'AIAssistant.usp_Knowledge_Freshness' @{ ActionId = 1 }
    $bd = $big[0].Rows | Where-Object { $_.PortalCode -eq 'diocese' }
    Write-Host ("      diocese at volume: uncovered {0}, orphaned {1}, thin {2}, FAQ {3}" -f $bd.UncoveredCount, $bd.OrphanedCount, $bd.ThinCount, $bd.FaqNeedsReviewCount)
    Test-Check 'perf: the diocese uncovered and FAQ counts at volume are what the seed says (5 moved pages of the last 100 + /new-page; 1,667 stale FAQ of 2,500 + 2)' "$($bd.UncoveredCount)/$($bd.FaqNeedsReviewCount)" '6/1669'
}
finally {
    $transaction.Rollback()
}
Test-Check 'perf: the seed was rolled back (no perf page or menu row is left)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage")/$(Invoke-Sql "SELECT (SELECT COUNT(1) FROM Diocese.ModuleFeature) + (SELECT COUNT(1) FROM Parish.ModuleFeature)")" "$existingPages/$existingMenu"

# ---- clean up: the catalog, the stub menu rows and the FAQ entries this harness made ----------------------------------------------------------------------
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqPhrase WHERE FaqId IN (SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'FRESH %')")
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'FRESH %'")
foreach ($t in 'KnowledgeFileRule', 'KnowledgeRelation', 'KnowledgeAction', 'KnowledgeField') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePage SET ParentId = NULL")
foreach ($t in 'KnowledgePage', 'KnowledgeEndpoint', 'KnowledgeTerm', 'KnowledgeVersion') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "DELETE FROM Diocese.ModuleFeature"); [void](Invoke-Sql "DELETE FROM Parish.ModuleFeature")

Write-Host ""
Write-Host "$($script:checks - $script:failures) of $($script:checks) checks passed, $($script:failures) failed."
$connection.Close()
if ($script:failures -gt 0) { exit 1 }
