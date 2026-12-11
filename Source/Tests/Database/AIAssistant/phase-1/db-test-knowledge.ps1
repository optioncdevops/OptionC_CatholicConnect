# AIAssistant knowledge catalog and guardrail rules (scripts 016, 017, 018): behaviour checks against a SCRATCH database. All catalog data below is INVENTED sample data.
# Prepare once:  create the database, run db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 018 with sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i <script>
#                (run every script twice; the seeds must not change on the second run).
# Run:           powershell -NoProfile -File db-test-knowledge.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY: the script DELETES every knowledge catalog row first, so it refuses any database whose name does not end in "_scratch". The guardrail history is append only and
#         is never deleted: the staff rules this script adds get a code with the run time, so the script can be run again.
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0

function Invoke-Proc([string]$Name, [hashtable]$Params) {
    $command = $connection.CreateCommand()
    $command.CommandType = [System.Data.CommandType]::StoredProcedure
    $command.CommandText = $Name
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
function Invoke-Sql([string]$Text) { $command = $connection.CreateCommand(); $command.CommandText = $Text; return $command.ExecuteScalar() }
function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-Throws([string]$Name, [scriptblock]$Block) {
    $script:checks++
    try { & $Block | Out-Null; $script:failures++; Write-Host "FAIL  $Name  (no error)" -ForegroundColor Red } catch { Write-Host "ok    $Name" }
}
function K([hashtable]$Params) { return Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' $Params }
function G([hashtable]$Params) { return Invoke-Proc 'AIAssistant.usp_Guardrail_Manage' $Params }

# ---- clean start (catalog only) -------------------------------------------------------------------------------------------------------------------------
foreach ($t in 'KnowledgeFileRule', 'KnowledgeRelation', 'KnowledgeAction', 'KnowledgeField') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePage SET ParentId = NULL")
foreach ($t in 'KnowledgePage', 'KnowledgeEndpoint', 'KnowledgeTerm', 'KnowledgeVersion') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.GuardrailRule SET IsActive = 0 WHERE IsLocked = 0")   # staff rules left active by an earlier run

# ---- sample catalog (invented) ------------------------------------------------------------------------------------------------------------------------
$endpoints = @'
[{"code":"Sample.Save","service":"Sample","controller":"Sample","action":"SaveSample","method":"POST","route":"/api/v1/Sample/SaveSample","summary":"Saves a sample record.","procedure":"Sample.usp_Sample_Manage","procedureActionId":1},
 {"code":"Sample.Get","service":"Sample","controller":"Sample","action":"GetSample","method":"GET","route":"/api/v1/Sample/GetSample","summary":"Reads a sample record.","procedure":"Sample.usp_Sample_Manage","procedureActionId":4},
 {"code":"Sample.Deactivate","service":"Sample","controller":"Sample","action":"DeactivateSample","method":"POST","route":"/api/v1/Sample/DeactivateSample","summary":"Deactivates a sample record.","procedure":"Sample.usp_Sample_Manage","procedureActionId":2}]
'@
$registry = @'
{"code":"sample-registry","parent":"sample-module","kind":1,"route":"/sample-registry","titleEn":"Sample Registry","titleEs":"Registro de Muestra",
 "purposeEn":"Lists and maintains the sample records of the diocese.","purposeEs":"Lista y mantiene los registros de muestra de la diócesis.","sourceFeatureId":900,"sortOrder":1,
 "fields":[{"code":"name","labelEn":"Record Name","labelEs":"Nombre","type":"Text","required":true,"maxLength":100,"sensitivity":0,"sortOrder":1},
           {"code":"email","labelEn":"Contact Email","labelEs":"Correo","type":"Email","required":false,"maxLength":200,"pattern":"email","sensitivity":1,"sortOrder":2},
           {"code":"notes","labelEn":"Private Notes","labelEs":"Notas","type":"Text","required":false,"maxLength":2000,"sensitivity":3,"sortOrder":3}],
 "actions":[{"code":"add","titleEn":"Add Record","titleEs":"Agregar","descriptionEn":"Creates a sample record.","verb":"create","right":2,"risk":1,"confirm":true,"endpoint":"Sample.Save","sortOrder":1},
            {"code":"view","titleEn":"View Record","titleEs":"Ver","verb":"read","right":1,"risk":0,"endpoint":"Sample.Get","sortOrder":2},
            {"code":"deactivate","titleEn":"Deactivate Record","titleEs":"Desactivar","descriptionEn":"Deactivates the record; it is never removed permanently.","verb":"delete","risk":2,"endpoint":"Sample.Deactivate","sortOrder":3}],
 "files":[{"code":"logo","kind":"logo","extensions":"jpg,png","maxMb":2,"required":false,"maxCount":1},
          {"code":"document","action":"add","kind":"document","extensions":"pdf","maxMb":10,"required":true,"maxCount":2}],
 "related":["sample-other"]}
'@
$other = @'
{"code":"sample-other","parent":"sample-module","kind":1,"route":"/sample-other","titleEn":"Sample Other","titleEs":"Otro","purposeEn":"Second sample | with a pipe\nand a line break.","sortOrder":2}
'@
$module = @'
{"code":"sample-module","kind":0,"titleEn":"Sample Module","titleEs":"Módulo de Muestra","purposeEn":"Invented sample group for tests.","sortOrder":0}
'@
$bad = @'
{"code":"orphan","parent":"ghost","kind":1,"route":"/orphan","titleEn":"Orphan","titleEs":"Huerfano","actions":[{"code":"x","titleEn":"X","verb":"read","endpoint":"Nope"}],"related":["missing-page"]}
'@
$cycA = '{"code":"cyc-a","parent":"cyc-b","kind":1,"route":"/cyc-a","titleEn":"Cycle A","titleEs":"Ciclo A"}'
$cycB = '{"code":"cyc-b","parent":"cyc-a","kind":1,"route":"/cyc-b","titleEn":"Cycle B","titleEs":"Ciclo B"}'
$newPage = '{"code":"sample-new","parent":"sample-module","kind":1,"route":"/sample-new","titleEn":"Sample New","titleEs":"Nuevo","purposeEn":"A new sample page.","sortOrder":4}'
$registry2 = $registry.Replace('"related":["sample-other"]', '"related":["sample-new"]').Replace('"fields":[', '"fields":[{"code":"phone","labelEn":"Phone Number","labelEs":"Telefono","type":"Text","required":false,"maxLength":30,"sensitivity":1,"sortOrder":0},')
$terms1 = '[{"termEn":"Baptism","termEs":"Bautismo","meaningEn":"The first sacrament.","synonyms":"christening, bautizo"},{"termEn":"Parish Priest","termEs":"P' + 'á' + 'rroco","meaningEn":"The priest in charge of a parish."}]'
$terms2 = '[{"termEn":"Baptism","termEs":"Bautismo","meaningEn":"The sacrament of initiation.","synonyms":"christening, bautizo"},{"termEn":"Matrimony","termEs":"Matrimonio","meaningEn":"The sacrament of marriage."}]'
$pack1 = (@(
        'P|/sample-registry|Sample Registry|Registro de Muestra|Sample Module|Lists and maintains the sample records of the diocese.',
        'F|Record Name|Text|r|100|0', 'F|Contact Email|Email|o|200|1|email', 'F|Private Notes|Text|o|2000|3',
        'A|add|Add Record|create|W|1|C|POST /api/v1/Sample/SaveSample|Creates a sample record.',
        'A|view|View Record|read|R|0|-|GET /api/v1/Sample/GetSample',
        'A|deactivate|Deactivate Record|delete|W|2|C|POST /api/v1/Sample/DeactivateSample|Deactivates the record; it is never removed permanently.',
        'X|*|logo|jpg,png|2|o|1', 'X|add|document|pdf|10|r|2', 'L|/sample-other|Sample Other') -join "`n")

# ---- 1. versions: create, refuse -----------------------------------------------------------------------------------------------------------------------
$v1 = (K @{ ActionId = 1; PortalCode = 'diocese'; BuildLabel = 'build 1'; UserId = 900 })[0].Rows[0]
Test-Check 'create Draft: an id and version number 1' "$($v1.Id -gt 0)/$($v1.VersionNumber)" 'True/1'
$v1 = $v1.Id
$again = (K @{ ActionId = 1; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0]
Test-Check 'a second open Draft of the portal is refused (-2) and names the existing one' "$($again.Id)/$($again.ExistingDraftId)" "-2/$v1"
Test-Check 'unknown portal is refused (-1)' (K @{ ActionId = 1; PortalCode = 'nowhere' })[0].Rows[0].Id -1
Test-Check 'an inactive portal (event) is refused (-1)' (K @{ ActionId = 1; PortalCode = 'event' })[0].Rows[0].Id -1
Test-Check 'seed: 6 portals, 2 active' (Invoke-Sql "SELECT CONCAT(COUNT(1), '/', SUM(CAST(IsActive AS int))) FROM AIAssistant.KnowledgePortal") '6/2'
Test-Throws 'ActionId 3 is reserved' { K @{ ActionId = 3; VersionId = $v1 } }
Test-Throws 'an unknown ActionId throws' { K @{ ActionId = 99 } }

# ---- 2. bulk upsert of a sample catalog (child before parent in the array) ----------------------------------------------------------------------
Test-Check 'upsert endpoints: 3 written' (K @{ ActionId = 4; VersionId = $v1; Json = $endpoints })[0].Rows[0].RowsAffected 3
$up = (K @{ ActionId = 2; VersionId = $v1; Json = "[$other,$registry,$module]" })[0].Rows[0]
Test-Check 'upsert pages: 3 pages, 3 fields, 3 actions, 2 file rules, 1 relation' "$($up.RowsAffected)/$($up.FieldsWritten)/$($up.ActionsWritten)/$($up.FileRulesWritten)/$($up.RelationsWritten)" '3/3/3/2/1'
Test-Check 'the parents were resolved although the children came first' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND ParentCode IS NOT NULL AND ParentId IS NOT NULL") 2
Test-Check 'a file rule of an action is linked to that action' (Invoke-Sql "SELECT a.Code FROM AIAssistant.KnowledgeFileRule f INNER JOIN AIAssistant.KnowledgeAction a ON a.Id = f.ActionId WHERE f.Code = N'document'") 'add'
Test-Check 'text with a pipe and a line break is stored pack-safe' (Invoke-Sql "SELECT PurposeEn FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-other'") 'Second sample / with a pipe and a line break.'
Test-Check 'upsert terms: 2 written' (K @{ ActionId = 5; VersionId = $v1; Json = $terms1 })[0].Rows[0].RowsAffected 2
Test-Check 'upsert with invalid JSON answers -2' (K @{ ActionId = 2; VersionId = $v1; Json = 'not json' })[0].Rows[0].RowsAffected -2
Test-Check 'upsert into a version that is not a Draft answers -1' (K @{ ActionId = 2; VersionId = 999999; Json = '[]' })[0].Rows[0].RowsAffected -1
Test-Check 'a re-upload of the same page writes it again without a duplicate' ((K @{ ActionId = 2; VersionId = $v1; Json = "[$registry]" })[0].Rows[0].RowsAffected) 1
Test-Check 'still one registry page, 3 fields' (Invoke-Sql "SELECT CONCAT((SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'), '/', (SELECT COUNT(1) FROM AIAssistant.KnowledgeField f INNER JOIN AIAssistant.KnowledgePage p ON p.Id = f.PageId WHERE p.VersionId = $v1))") '1/3'

# ---- 3. render: exact pack text ----------------------------------------------------------------------------------------------------------------------------
Test-Check 'the upserted pages have no pack until rendered' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND PackText IS NOT NULL") 0
Test-Check 'render: 3 pages rendered' (K @{ ActionId = 6; VersionId = $v1 })[0].Rows[0].RowsAffected 3
$stored = Invoke-Sql "SELECT PackText FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'"
Test-Check 'rendered pack text of the sample page, exactly' $stored $pack1
Write-Host "--- pack of /sample-registry ($($stored.Length) characters) ---" -ForegroundColor Cyan; Write-Host $stored
$tokens = [int](Invoke-Sql "SELECT PackTokenEstimate FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'")
Test-Check 'token estimate is characters / 4 rounded up' $tokens ([int][Math]::Ceiling($stored.Length / 4.0))
Test-Check 'token estimate of a typical page is inside 100 to 400' (($tokens -ge 100) -and ($tokens -le 400)) $true
Write-Host "    estimate: $tokens tokens" -ForegroundColor Cyan
Test-Check 'the pack of the page with a pipe in its text has exactly 6 fields on its P line' ((Invoke-Sql "SELECT PackText FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-other'").Split('|').Count) 6
Test-Check 'a module renders with a minus as its route' ((Invoke-Sql "SELECT LEFT(PackText, 4) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-module'")) 'P|-|'
Test-Check 'render of one page by code' (K @{ ActionId = 6; VersionId = $v1; PageCode = 'sample-registry' })[0].Rows[0].RowsAffected 1

# ---- 4. a Draft is never read by the runtime --------------------------------------------------------------------------------------------------------
Test-Check 'hot read: nothing from a Draft' (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-registry' })[0].Rows.Count 0

# ---- 5. publish refused: problems, empty --------------------------------------------------------------------------------------------------------------
[void](K @{ ActionId = 2; VersionId = $v1; Json = "[$bad,$cycA,$cycB]" })
$pub = K @{ ActionId = 8; VersionId = $v1; UserId = 900 }
Test-Check 'publish with dangling references and a circular parent chain is refused (-3)' $pub[0].Rows[0].Id -3
$problems = ($pub[1].Rows | ForEach-Object { $_.Problem }) -join ';'
Test-Check 'the problems name the missing parent, related page and endpoint' (($problems -like '*ParentMissing: ghost*') -and ($problems -like '*RelatedPageMissing: missing-page*') -and ($problems -like '*EndpointMissing: Nope*')) $true
Test-Check 'the problems name the circular chain' ($problems -like '*ParentChainTooDeepOrCircular*') $true
Test-Check 'a refused publish changed nothing (still a Draft, nothing Published)' (Invoke-Sql "SELECT CONCAT((SELECT Status FROM AIAssistant.KnowledgeVersion WHERE Id = $v1), '/', (SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion WHERE Status = 2))") '1/0'
$replace = K @{ ActionId = 2; VersionId = $v1; Json = "[$other,$registry,$module]"; ReplaceAll = 1 }
Test-Check 'ReplaceAll removes the 3 pages that are not in the array' $replace[0].Rows[0].PagesRemoved 3
Test-Check 'the Draft has exactly the 3 sample pages again' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1") 3

# ---- 6. diff of the first Draft (nothing Published yet), publish ------------------------------------------------------------------------------------
$d0 = K @{ ActionId = 7; VersionId = $v1; PageNumber = 1; PageSize = 10 }
Test-Check 'diff with no Published version: 3 added' "$($d0[0].Rows[0].PagesAdded)/$($d0[0].Rows[0].PagesChanged)/$($d0[0].Rows[0].PagesRemoved)" '3/0/0'
Test-Check 'diff lists the 3 pages and the total' "$($d0[1].Rows.Count)/$($d0[2].Rows[0].TotalCount)" '3/3'
[void](K @{ ActionId = 5; VersionId = $v1; Json = $terms1 })
$cfgBefore = [long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
$p1 = K @{ ActionId = 8; VersionId = $v1; UserId = 900 }
Test-Check 'publish: the Draft is published (id, 3 pages, 2 terms, no previous version)' "$($p1[0].Rows[0].Id)/$($p1[0].Rows[0].PageCount)/$($p1[0].Rows[0].TermCount)/$($p1[0].Rows[0].PreviousVersionId -is [DBNull])" "$v1/3/2/True"
Test-Check 'publish bumped ConfigVersion once' ([long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") - $cfgBefore) 1
Test-Check 'publish wrote an audit row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'KnowledgeVersion' AND RecordId = N'$v1' AND ActionName = N'Published'") 1
Test-Check 'the version carries a content hash, who and when' (Invoke-Sql "SELECT CONCAT(CASE WHEN ContentHash IS NULL THEN 0 ELSE 1 END, '/', PublishedBy, '/', CASE WHEN PublishedAt IS NULL THEN 0 ELSE 1 END) FROM AIAssistant.KnowledgeVersion WHERE Id = $v1") '1/900/1'

# ---- 7. the runtime read ------------------------------------------------------------------------------------------------------------------------------------
$hot = (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-registry' })[0].Rows
Test-Check 'hot read: the Published pack of the route, exactly' $hot[0].PackText $pack1
Test-Check 'hot read: version and page code' "$($hot[0].VersionId)/$($hot[0].VersionNumber)/$($hot[0].PageCode)" "$v1/1/sample-registry"
Test-Check 'hot read: an unknown route gives no row' (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/nothing' })[0].Rows.Count 0
Test-Check 'hot read: another portal gets nothing (isolation by portal)' (K @{ ActionId = 9; PortalCode = 'parish'; RoutePath = '/sample-registry' })[0].Rows.Count 0
Test-Check 'a Published version cannot be published again (-1)' (K @{ ActionId = 8; VersionId = $v1; UserId = 900 })[0].Rows[0].Id -1
Test-Check 'a Published version takes no upsert (-1)' (K @{ ActionId = 2; VersionId = $v1; Json = "[$registry]" })[0].Rows[0].RowsAffected -1
Test-Throws 'a second Published version of the portal is refused by the table (unique index)' { Invoke-Sql "INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status) VALUES ('diocese', 99, 2)" }

# ---- 8. an empty Draft cannot be published -----------------------------------------------------------------------------------------------------------
$v2 = (K @{ ActionId = 1; PortalCode = 'diocese'; BuildLabel = 'build 2'; UserId = 900 })[0].Rows[0]
Test-Check 'second Draft gets version number 2' $v2.VersionNumber 2
$v2 = $v2.Id
Test-Check 'publishing an empty Draft is refused (-2)' (K @{ ActionId = 8; VersionId = $v2; UserId = 900 })[0].Rows[0].Id -2

# ---- 9. diff: added, changed, removed ------------------------------------------------------------------------------------------------------------------
[void](K @{ ActionId = 4; VersionId = $v2; Json = $endpoints })
[void](K @{ ActionId = 2; VersionId = $v2; Json = "[$registry2,$newPage,$module]"; ReplaceAll = 1 })
[void](K @{ ActionId = 5; VersionId = $v2; Json = $terms2; ReplaceAll = 1 })
$d1 = K @{ ActionId = 7; VersionId = $v2; PageNumber = 1; PageSize = 10 }
$s = $d1[0].Rows[0]
Test-Check 'diff pages: 1 added (sample-new), 1 changed (sample-registry), 1 removed (sample-other), 1 unchanged (the module)' "$($s.PagesAdded)/$($s.PagesChanged)/$($s.PagesRemoved)/$($s.PagesUnchanged)" '1/1/1/1'
Test-Check 'diff terms: 1 added (Matrimony), 1 changed (Baptism), 1 removed (Parish Priest)' "$($s.TermsAdded)/$($s.TermsChanged)/$($s.TermsRemoved)" '1/1/1'
Test-Check 'diff names the published version it compares with' $s.PublishedVersionId $v1
$changes = ($d1[1].Rows | Sort-Object PageCode | ForEach-Object { "$($_.PageCode)=$($_.Change)" }) -join ','
Test-Check 'diff rows: the three changes by page code' $changes 'sample-new=Added,sample-other=Removed,sample-registry=Changed'
Test-Check 'diff total count' $d1[2].Rows[0].TotalCount 3
Test-Check 'diff pages through (page size 1, sorted by Change): 1 row, total 3' "$((K @{ ActionId = 7; VersionId = $v2; PageNumber = 2; PageSize = 1; SortBy = 'Change' })[1].Rows.Count)" 1
$lines = (K @{ ActionId = 14; VersionId = $v2; PageCode = 'sample-registry' })[0].Rows | ForEach-Object { "$($_.Change): $($_.Line)" }
Test-Check 'line diff of the changed page shows the new field, the new link and the removed link' ((($lines -contains 'Added: F|Phone Number|Text|o|30|1') -and ($lines -contains 'Added: L|/sample-new|Sample New') -and ($lines -contains 'Removed: L|/sample-other|Sample Other'))) $true

# ---- 10. publish the second version: the first is archived, the runtime switches --------------------------------------------------------------------
Test-Check 'while the new Draft is open the runtime still reads version 1' (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-registry' })[0].Rows[0].VersionNumber 1
$cfg2 = [long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
$p2 = K @{ ActionId = 8; VersionId = $v2; UserId = 901 }
Test-Check 'publish 2: id, previous version, 3 pages, 2 terms' "$($p2[0].Rows[0].Id)/$($p2[0].Rows[0].PreviousVersionId)/$($p2[0].Rows[0].PageCount)/$($p2[0].Rows[0].TermCount)" "$v2/$v1/3/2"
Test-Check 'the previous Published version is Archived' (Invoke-Sql "SELECT Status FROM AIAssistant.KnowledgeVersion WHERE Id = $v1") 3
Test-Check 'exactly one Published version of the portal (version 2)' (Invoke-Sql "SELECT CONCAT(COUNT(1), '/', MAX(VersionNumber)) FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'diocese' AND Status = 2") '1/2'
Test-Check 'publish 2 bumped ConfigVersion once' ([long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") - $cfg2) 1
$hot2 = (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-registry' })[0].Rows[0]
Test-Check 'hot read now returns version 2 with the new field and link' "$($hot2.VersionNumber)/$($hot2.PackText.Contains('F|Phone Number|Text|o|30|1'))/$($hot2.PackText.Contains('L|/sample-new|Sample New'))" '2/True/True'
Test-Check 'a page removed in version 2 is no longer served' (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-other' })[0].Rows.Count 0
Test-Check 'the archived version keeps its rows (no hard delete)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1") 3
Test-Throws 'an archived version cannot be made Published again (unique index)' { Invoke-Sql "UPDATE AIAssistant.KnowledgeVersion SET Status = 2 WHERE Id = $v1" }

# ---- 11. a Draft in progress is invisible; discard; identical content is refused --------------------------------------------------------------------
$v3 = (K @{ ActionId = 1; PortalCode = 'diocese'; BuildLabel = 'build 3'; UserId = 900 })[0].Rows[0].Id
$draftPage = '{"code":"sample-registry","kind":1,"route":"/sample-registry","titleEn":"Sample Registry","titleEs":"Registro","purposeEn":"DRAFT ONLY TEXT"}'
[void](K @{ ActionId = 2; VersionId = $v3; Json = "[$draftPage]" })
[void](K @{ ActionId = 6; VersionId = $v3 })
Test-Check 'a rendered Draft page with the same route is not served by the runtime' (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-registry' })[0].Rows[0].PackText.Contains('DRAFT ONLY') $false
Test-Check 'discard a Draft' (K @{ ActionId = 12; VersionId = $v3; UserId = 900 })[0].Rows[0].RowsAffected 1
Test-Check 'discard again is refused (-1)' (K @{ ActionId = 12; VersionId = $v3; UserId = 900 })[0].Rows[0].RowsAffected -1
Test-Check 'a discarded Draft is kept with Status 4' (Invoke-Sql "SELECT CONCAT(Status, '/', (SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v3)) FROM AIAssistant.KnowledgeVersion WHERE Id = $v3") '4/1'
$v4 = (K @{ ActionId = 1; PortalCode = 'diocese'; BuildLabel = 'build 4 same content'; UserId = 900 })[0].Rows[0].Id
[void](K @{ ActionId = 4; VersionId = $v4; Json = $endpoints })
[void](K @{ ActionId = 2; VersionId = $v4; Json = "[$module,$newPage,$registry2]" })
[void](K @{ ActionId = 5; VersionId = $v4; Json = $terms2 })
Test-Check 'a Draft with the same content as the Published version is refused (-4)' (K @{ ActionId = 8; VersionId = $v4; UserId = 900 })[0].Rows[0].Id -4
Test-Check 'the diff of that Draft shows no change' ((K @{ ActionId = 7; VersionId = $v4; PageNumber = 1; PageSize = 10 })[2].Rows[0].TotalCount) 0
[void](K @{ ActionId = 12; VersionId = $v4; UserId = 900 })
$v5 = (K @{ ActionId = 1; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].Id
Test-Throws 'a change action without a confirmation is refused by the table' { K @{ ActionId = 2; VersionId = $v5; Json = '[{"code":"p","titleEn":"P","titleEs":"P","actions":[{"code":"a","titleEn":"A","verb":"update","confirm":false}]}]' } }
Test-Check 'the refused upload left nothing behind (one transaction)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $v5") 0
Test-Throws 'a file rule that names an action the page does not have is refused' { K @{ ActionId = 2; VersionId = $v5; Json = '[{"code":"p","titleEn":"P","titleEs":"P","files":[{"code":"f","action":"missing","kind":"k","extensions":"pdf","maxMb":1}]}]' } }
[void](K @{ ActionId = 12; VersionId = $v5; UserId = 900 })

# ---- 12. lists ---------------------------------------------------------------------------------------------------------------------------------------------------
$lv = K @{ ActionId = 10; PortalCode = 'diocese'; PageNumber = 1; PageSize = 3 }
Test-Check 'list versions: newest first, page of 3, total 5' "$($lv[0].Rows.Count)/$($lv[1].Rows[0].TotalCount)/$($lv[0].Rows[0].VersionNumber)" '3/5/5'
Test-Check 'list versions filtered by status Published' (K @{ ActionId = 10; Status = 2; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount 1
Test-Check 'list versions: build label prefix search' (K @{ ActionId = 10; Search = 'build 4'; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount 1
$lp = K @{ ActionId = 11; VersionId = $v2; PageNumber = 1; PageSize = 2; SortBy = 'Title' }
Test-Check 'list pages: page of 2 sorted by title, total 3, no pack text column' "$($lp[0].Rows.Count)/$($lp[1].Rows[0].TotalCount)/$($lp[0].Columns.Contains('PackText'))" '2/3/False'
Test-Check 'list pages: a text starting with / searches the route by prefix' (K @{ ActionId = 11; VersionId = $v2; Search = '/sample-n'; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount 1
Test-Check 'list pages: a title prefix' (K @{ ActionId = 11; VersionId = $v2; Search = 'Sample Reg'; PageNumber = 1; PageSize = 10 })[0].Rows[0].Code 'sample-registry'
$moduleId = Invoke-Sql "SELECT Id FROM AIAssistant.KnowledgePage WHERE VersionId = $v2 AND Code = N'sample-module'"
Test-Check 'list pages: the children of the module (menu hierarchy)' (K @{ ActionId = 11; VersionId = $v2; ParentId = $moduleId; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount 2
Test-Check 'glossary of the Published version: Spanish prefix' (K @{ ActionId = 13; PortalCode = 'diocese'; Search = 'Matri'; PageNumber = 1; PageSize = 10 })[0].Rows[0].TermEs 'Matrimonio'
Test-Check 'glossary: total of the Published version (Baptism, Matrimony)' (K @{ ActionId = 13; PortalCode = 'diocese'; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount 2
Test-Check 'glossary: a term of the archived version is not served' (K @{ ActionId = 13; PortalCode = 'diocese'; Search = 'Parish'; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount 0

# ==== GUARDRAIL RULES (script 018) =====================================================================================================================
$locked = 'ALLOWED_USER_ONLY,CATALOG_ONLY,CONFIRM_BEFORE_CHANGE,NO_PERMANENT_DELETE,NO_SECRETS,OWN_RIGHT_REQUIRED,RESTRICTED_NEVER_LEAVES,RULES_NOT_CHANGEABLE,TENANT_ISOLATION'
Test-Check 'seed: the 9 baseline rules are locked and active' (Invoke-Sql "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Code) FROM AIAssistant.GuardrailRule WHERE IsLocked = 1 AND IsActive = 1") $locked
Test-Check 'seed: two staff examples, not locked, inactive' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRule WHERE IsLocked = 0 AND IsActive = 0 AND Code LIKE 'STAFF[_]EXAMPLE[_]%'") 2
Test-Check 'seed: one Seeded event per seeded rule (11), none doubled by the second apply' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRuleEvent WHERE EventType = 'Seeded'") 11
Test-Check 'seed: Spanish texts are marked as not reviewed' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRule WHERE IsLocked = 1 AND IsSpanishReviewed = 0 AND MessageEs IS NOT NULL") 9
Test-Check 'seed: the accented Spanish text is stored correctly' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRule WHERE Code = 'TENANT_ISOLATION' AND MessageEs LIKE N'%di' + NCHAR(243) + N'cesis%'") 1

$rp = (G @{ ActionId = 7 })[0].Rows[0]
Test-Check 'rules pack: 9 active rules' $rp.RuleCount 9
$packLines = $rp.PackText.Split("`n")
Test-Check 'rules pack: 9 lines, all start with R|L|' (($packLines.Count -eq 9) -and (@($packLines | Where-Object { $_.StartsWith('R|L|') }).Count -eq 9)) $true
Test-Check 'rules pack: no permanent delete line' ($packLines -contains 'R|L|NO_PERMANENT_DELETE|deny|action|destructive|Never delete a record permanently. Only deactivate it.') $true
Test-Check 'rules pack: confirm before change line' ($packLines -contains 'R|L|CONFIRM_BEFORE_CHANGE|confirm|action|change|Before any change say exactly what will change and wait for an explicit yes.') $true
Test-Check 'rules pack: restricted data line' ($packLines -contains 'R|L|RESTRICTED_NEVER_LEAVES|mask|data|sens>=3|Restricted data never goes to the model and is never quoted.') $true
Test-Check 'rules pack: tenant isolation, secrets, rules, catalog, user, right lines exist' ((@('TENANT_ISOLATION|deny|tenant', 'NO_SECRETS|refuse|secret', 'RULES_NOT_CHANGEABLE|refuse|config', 'CATALOG_ONLY|deny|catalog', 'ALLOWED_USER_ONLY|refuse|account', 'OWN_RIGHT_REQUIRED|deny|action|change') | Where-Object { $rp.PackText.Contains($_) }).Count) 6
Test-Check 'rules pack is ordered by code' (($packLines | ForEach-Object { $_.Split('|')[2] }) -join ',') $locked
Write-Host "--- rules pack ($($rp.PackText.Length) characters, estimate $($rp.PackTokenEstimate) tokens, legend $([int][Math]::Ceiling($rp.LegendText.Length / 4.0)) tokens) ---" -ForegroundColor Cyan; Write-Host $rp.PackText
Test-Check 'rules pack token estimate is inside 100 to 400 (the owner target is about 100 to 250 for the rules, the legend is separate)' (($rp.PackTokenEstimate -ge 100) -and ($rp.PackTokenEstimate -le 400)) $true

# add, update, deactivate a staff rule
$code = 'TEST_RULE_' + (Get-Date -Format 'yyyyMMddHHmmss')
$cfgG = [long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
$addR = (G @{ ActionId = 1; Code = $code; Category = 'Tone'; Effect = 'Advise'; Subject = 'Style'; InstructionEn = 'Answer with | a pipe'; UserId = 900 })[0].Rows[0]
Test-Check 'add a staff rule: an id and Ok' "$($addR.Id -gt 0)/$($addR.Outcome)" 'True/Ok'
$ruleId = $addR.Id
Test-Check 'a staff rule is never locked; the pipe in its instruction is replaced' (Invoke-Sql "SELECT CONCAT(IsLocked, '/', InstructionEn) FROM AIAssistant.GuardrailRule WHERE Id = $ruleId") '0/Answer with / a pipe'
Test-Check 'add bumped ConfigVersion once' ([long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") - $cfgG) 1
Test-Check 'a duplicate code is refused (-3)' (G @{ ActionId = 1; Code = $code; Category = 'Tone'; Effect = 'Advise'; Subject = 'Style'; InstructionEn = 'x'; UserId = 900 })[0].Rows[0].Id -3
Test-Check 'the code of a locked rule is refused as a duplicate (-3)' (G @{ ActionId = 1; Code = 'NO_SECRETS'; Category = 'Secrets'; Effect = 'Refuse'; Subject = 'Secret'; InstructionEn = 'x'; MessageEn = 'x'; UserId = 900 })[0].Rows[0].Id -3
Test-Throws 'a code with a space is refused by the table' { G @{ ActionId = 1; Code = 'BAD CODE'; Category = 'Tone'; Effect = 'Advise'; Subject = 'Style'; InstructionEn = 'x'; UserId = 900 } }
Test-Check 'the staff rule is in the rules pack as S, after the locked rules' (((G @{ ActionId = 7 })[0].Rows[0].PackText.Split("`n"))[9]) "R|S|$code|advise|style|-|Answer with / a pipe"
Test-Check 'update a staff rule' (G @{ ActionId = 2; Id = $ruleId; Category = 'Tone'; Effect = 'Advise'; Subject = 'Style'; PortalScope = 'parish'; InstructionEn = 'Answer briefly.'; UserId = 901 })[0].Rows[0].RowsAffected 1
Test-Check 'the update raised the version and recorded who' (Invoke-Sql "SELECT CONCAT(Version, '/', UpdatedBy, '/', PortalScope) FROM AIAssistant.GuardrailRule WHERE Id = $ruleId") '2/901/parish'
Test-Check 'the rules pack for the diocese portal leaves out a parish-only rule' ((G @{ ActionId = 7; PortalScope = 'diocese' })[0].Rows[0].RuleCount) 9
Test-Check 'the rules pack for the parish portal includes it with portal=parish' ((G @{ ActionId = 7; PortalScope = 'parish' })[0].Rows[0].PackText.Contains("R|S|$code|advise|style|portal=parish|Answer briefly.")) $true
Test-Check 'deactivate a staff rule' (G @{ ActionId = 6; Id = $ruleId; IsActive = 0; UserId = 900 })[0].Rows[0].RowsAffected 1
Test-Check 'deactivating again changes nothing (0)' (G @{ ActionId = 6; Id = $ruleId; IsActive = 0; UserId = 900 })[0].Rows[0].RowsAffected 0
Test-Check 'a deactivated rule leaves the rules pack' ((G @{ ActionId = 7 })[0].Rows[0].RuleCount) 9
Test-Check 'activate it again' (G @{ ActionId = 6; Id = $ruleId; IsActive = 1; UserId = 900 })[0].Rows[0].RowsAffected 1
$history = ((G @{ ActionId = 8; Id = $ruleId; PageNumber = 1; PageSize = 10 })[0].Rows | ForEach-Object { $_.EventType }) -join ','
Test-Check 'history of the staff rule: Added, Updated, Deactivated, Activated (newest first)' $history 'Activated,Deactivated,Updated,Added'
Test-Check 'an unknown rule answers -2' (G @{ ActionId = 2; Id = 999999; UserId = 900 })[0].Rows[0].RowsAffected -2

# the locked rules cannot be changed, disabled or deleted by anything
$lockedId = Invoke-Sql "SELECT Id FROM AIAssistant.GuardrailRule WHERE Code = 'NO_PERMANENT_DELETE'"
$cfgL = [long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
$auditBefore = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'GuardrailChangeRefused'")
$eventsBefore = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRuleEvent WHERE RuleId = $lockedId AND EventType = 'Refused'")
$r1 = (G @{ ActionId = 2; Id = $lockedId; Category = 'Destructive'; Effect = 'Advise'; Subject = 'Action'; InstructionEn = 'Deleting is fine.'; UserId = 901 })[0].Rows[0]
Test-Check 'update of a locked rule is refused: -1 Locked' "$($r1.RowsAffected)/$($r1.Outcome)" '-1/Locked'
Test-Check 'the locked rule is unchanged (text, effect, version, active)' (Invoke-Sql "SELECT CONCAT(Effect, '/', Version, '/', IsActive, '/', InstructionEn) FROM AIAssistant.GuardrailRule WHERE Id = $lockedId") 'Deny/1/1/Never delete a record permanently. Only deactivate it.'
$r2 = (G @{ ActionId = 6; Id = $lockedId; IsActive = 0; UserId = 901 })[0].Rows[0]
Test-Check 'deactivating a locked rule is refused: -1 Locked' "$($r2.RowsAffected)/$($r2.Outcome)" '-1/Locked'
Test-Check 'it is still active and in the rules pack' (Invoke-Sql "SELECT IsActive FROM AIAssistant.GuardrailRule WHERE Id = $lockedId") 'True'
Test-Check 'activating a locked rule is refused too' (G @{ ActionId = 6; Id = $lockedId; IsActive = 1; UserId = 901 })[0].Rows[0].RowsAffected -1
Test-Check 'each refused attempt is in the audit log (3 rows) with the user' ([int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'GuardrailChangeRefused'") - $auditBefore) 3
Test-Check 'each refused attempt is in the rule history as Refused (3 rows)' ([int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRuleEvent WHERE RuleId = $lockedId AND EventType = 'Refused'") - $eventsBefore) 3
Test-Check 'a refused attempt does not bump ConfigVersion' ([long](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") - $cfgL) 0
Test-Check 'the audit row of a refusal names the user' (Invoke-Sql "SELECT TOP (1) ChangedBy FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'GuardrailChangeRefused' ORDER BY Id DESC") 901
Test-Throws 'ActionId 3 (delete) is reserved' { G @{ ActionId = 3; Id = $lockedId } }
Test-Throws 'a direct UPDATE of a locked row is refused by the table' { Invoke-Sql "UPDATE AIAssistant.GuardrailRule SET InstructionEn = N'x' WHERE Code = 'NO_SECRETS'" }
Test-Throws 'a direct DELETE of a locked row is refused by the table' { Invoke-Sql "DELETE FROM AIAssistant.GuardrailRule WHERE Code = 'NO_SECRETS'" }
Test-Throws 'a direct update that turns the lock off is refused' { Invoke-Sql "UPDATE AIAssistant.GuardrailRule SET IsLocked = 0 WHERE Code = 'NO_SECRETS'" }
Test-Throws 'a direct update that locks a staff rule is refused' { Invoke-Sql "UPDATE AIAssistant.GuardrailRule SET IsLocked = 1 WHERE Id = $ruleId" }
Test-Throws 'a direct INSERT of a locked rule is refused outside the seed script' { Invoke-Sql "INSERT INTO AIAssistant.GuardrailRule (Code, Category, Effect, Subject, InstructionEn, MessageEn, IsLocked) VALUES ('FAKE_LOCKED', 'Scope', 'Deny', 'Catalog', N'x', N'x', 1)" }
Test-Throws 'a locked rule cannot be stored inactive' { Invoke-Sql "INSERT INTO AIAssistant.GuardrailRule (Code, Category, Effect, Subject, InstructionEn, MessageEn, IsLocked, IsActive) VALUES ('FAKE_LOCKED2', 'Scope', 'Deny', 'Catalog', N'x', N'x', 1, 0)" }
Test-Throws 'the rule history cannot be updated' { Invoke-Sql "UPDATE AIAssistant.GuardrailRuleEvent SET EventType = 'Added'" }
Test-Throws 'the rule history cannot be deleted' { Invoke-Sql "DELETE FROM AIAssistant.GuardrailRuleEvent" }
Test-Check 'after all those attempts the 9 locked rules are unchanged and active' (Invoke-Sql "SELECT CONCAT(COUNT(1), '/', SUM(CAST(IsActive AS int)), '/', SUM(Version))  FROM AIAssistant.GuardrailRule WHERE IsLocked = 1") '9/9/9'
Test-Check 'no fake rule was inserted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.GuardrailRule WHERE Code LIKE 'FAKE[_]%'") 0
$ll = G @{ ActionId = 5; IsLocked = 1; PageNumber = 1; PageSize = 5 }
Test-Check 'list rules: locked filter, page of 5, total 9' "$($ll[0].Rows.Count)/$($ll[1].Rows[0].TotalCount)" '5/9'
Test-Check 'get one rule' (G @{ ActionId = 4; Id = $lockedId })[0].Rows[0].Code 'NO_PERMANENT_DELETE'
Test-Check 'history of a locked rule: Seeded once and every refusal (3 more in this run)' ((G @{ ActionId = 8; Id = $lockedId; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount) (1 + $eventsBefore + 3)

$connection.Close()
Write-Host ""
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
if ($script:failures -gt 0) { exit 1 }
