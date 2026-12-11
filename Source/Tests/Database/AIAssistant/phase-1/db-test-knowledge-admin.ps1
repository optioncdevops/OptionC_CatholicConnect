# AIAssistant knowledge catalog, STAFF actions (script 028: usp_Knowledge_Manage ActionIds 15 to 18 and the widened 10 and 13; script 027: the two staff menu rows): behaviour checks against a
# SCRATCH database. All catalog data below is INVENTED sample data.
# Prepare once:  create the database, run db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 028 with sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i <script>
#                (run every script twice; the seeds must not change on the second run).
# Run:           powershell -NoProfile -File db-test-knowledge-admin.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY: the script DELETES every knowledge catalog row first, so it refuses any database whose name does not end in "_scratch". Run order on one scratch database: db-test-chat.ps1 first
#         (it needs catalog rows this script deletes), then db-test-procedures.ps1, db-test-knowledge.ps1 and this script, or prepare a fresh database for each. The menu rows of script 027
#         are only read.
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

# ---- clean start (catalog only) -------------------------------------------------------------------------------------------------------------------------
foreach ($t in 'KnowledgeFileRule', 'KnowledgeRelation', 'KnowledgeAction', 'KnowledgeField') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePage SET ParentId = NULL")
foreach ($t in 'KnowledgePage', 'KnowledgeEndpoint', 'KnowledgeTerm', 'KnowledgeVersion') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }

# ---- script 027: the two staff menu rows ------------------------------------------------------------------------------------------------------------------
Test-Check '027: AI Knowledge row under the AI Integration group' (Invoke-Sql "SELECT CONCAT(ParentId, '|', Kind, '|', RoutePath, '|', Icon) FROM ParishAcutis.ModuleFeature WHERE Id = 24") '19|2|/ai-knowledge|BookOpenText'
Test-Check '027: AI Rules row under the AI Integration group' (Invoke-Sql "SELECT CONCAT(ParentId, '|', Kind, '|', RoutePath, '|', Icon) FROM ParishAcutis.ModuleFeature WHERE Id = 25") '19|2|/ai-rules|Gavel'
Test-Check '027: role 1 has Read/Write on 24 and 25' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId IN (24, 25) AND AccessRight = 1") 2
Test-Check '027: exactly one row per feature and role (a second run adds none)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE FeatureId IN (24, 25)") 2

# The audit log is never deleted: count against what is already there.
$audit17 = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'KnowledgePageEdited' AND ChangedBy = 900")
$audit18 = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'KnowledgeFieldSensitivity'")

# ---- sample catalog (invented) ------------------------------------------------------------------------------------------------------------------------
$endpoints = @'
[{"code":"Sample.Save","service":"Sample","controller":"Sample","action":"SaveSample","method":"POST","route":"/api/v1/Sample/SaveSample","summary":"Saves a sample record.","procedure":"Sample.usp_Sample_Manage","procedureActionId":1},
 {"code":"Sample.Get","service":"Sample","controller":"Sample","action":"GetSample","method":"GET","route":"/api/v1/Sample/GetSample","summary":"Reads a sample record.","procedure":"Sample.usp_Sample_Manage","procedureActionId":4}]
'@
$registry = @'
{"code":"sample-registry","parent":"sample-module","kind":1,"route":"/sample-registry","titleEn":"Sample Registry","titleEs":"Registro de Muestra",
 "purposeEn":"Lists and maintains the sample records of the diocese.","purposeEs":"Lista y mantiene los registros de muestra.","sourceFeatureId":900,"sortOrder":1,
 "fields":[{"code":"name","labelEn":"Record Name","labelEs":"Nombre","type":"Text","required":true,"maxLength":100,"sensitivity":0,"sortOrder":1},
           {"code":"email","labelEn":"Contact Email","labelEs":"Correo","type":"Email","required":false,"maxLength":200,"pattern":"email","sensitivity":1,"sortOrder":2},
           {"code":"notes","labelEn":"Private Notes","labelEs":"Notas","type":"Text","required":false,"maxLength":2000,"sensitivity":3,"sortOrder":3}],
 "actions":[{"code":"add","titleEn":"Add Record","titleEs":"Agregar","descriptionEn":"Creates a sample record.","verb":"create","right":2,"risk":1,"confirm":true,"endpoint":"Sample.Save","sortOrder":1},
            {"code":"view","titleEn":"View Record","titleEs":"Ver","verb":"read","right":1,"risk":0,"endpoint":"Sample.Get","sortOrder":2}],
 "files":[{"code":"logo","kind":"logo","extensions":"jpg,png","maxMb":2,"required":false,"maxCount":1},
          {"code":"document","action":"add","kind":"document","extensions":"pdf","maxMb":10,"required":true,"maxCount":2}],
 "related":["sample-other"]}
'@
$other = '{"code":"sample-other","parent":"sample-module","kind":1,"route":"/sample-other","titleEn":"Sample Other","titleEs":"Otro","purposeEn":"Second sample page.","sortOrder":2}'
$module = '{"code":"sample-module","kind":0,"titleEn":"Sample Module","titleEs":"Modulo de Muestra","purposeEn":"Invented sample group for tests.","sortOrder":0}'
$terms = '[{"termEn":"Baptism","termEs":"Bautismo","meaningEn":"The first sacrament.","synonyms":"christening, bautizo"}]'

# ---- 15 with nothing Published -----------------------------------------------------------------------------------------------------------------------------
Test-Check '15: a portal that does not exist is refused (-1)' (K @{ ActionId = 15; PortalCode = 'nowhere'; UserId = 900 })[0].Rows[0].Id -1
Test-Check '15: an inactive portal (event) is refused (-1)' (K @{ ActionId = 15; PortalCode = 'event'; UserId = 900 })[0].Rows[0].Id -1
Test-Check '15: no Published version to copy (-3), nothing written' "$((K @{ ActionId = 15; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].Id)/$(Invoke-Sql 'SELECT COUNT(1) FROM AIAssistant.KnowledgeVersion')" '-3/0'

# ---- build and publish version 1 with the existing actions ----------------------------------------------------------------------------------------------
$v1 = (K @{ ActionId = 1; PortalCode = 'diocese'; BuildLabel = 'admin test 1'; UserId = 900 })[0].Rows[0].Id
Test-Check '15: an open Draft already exists (-2) and is named' "$((K @{ ActionId = 15; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].Id)/$((K @{ ActionId = 15; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].ExistingDraftId)" "-2/$v1"
[void](K @{ ActionId = 4; VersionId = $v1; Json = $endpoints })
[void](K @{ ActionId = 2; VersionId = $v1; Json = "[$other,$registry,$module]" })
[void](K @{ ActionId = 5; VersionId = $v1; Json = $terms })

# ---- 16: one page of a Draft (rendered on the way) ------------------------------------------------------------------------------------------------------
$page = K @{ ActionId = 16; VersionId = $v1; PageCode = 'sample-registry' }
Test-Check '16: five result sets, always' $page.Count 5
Test-Check '16: the page row (route, portal, status Draft, parent, pack rendered)' "$($page[0].Rows[0].RoutePath)|$($page[0].Rows[0].PortalCode)|$($page[0].Rows[0].VersionStatus)|$($page[0].Rows[0].ParentCode)|$(-not [string]::IsNullOrEmpty($page[0].Rows[0].PackText))" '/sample-registry|diocese|1|sample-module|True'
Test-Check '16: the three fields in order with their sensitivity' (($page[1].Rows | ForEach-Object { "$($_.Code):$($_.Sensitivity)" }) -join ',') 'name:0,email:1,notes:3'
Test-Check '16: the two actions with their endpoint (method, route, procedure, procedure ActionId)' (($page[2].Rows | ForEach-Object { "$($_.Code)=$($_.HttpMethod) $($_.EndpointRoute) $($_.ProcedureName)#$($_.ProcedureActionId)" }) -join ';') 'add=POST /api/v1/Sample/SaveSample Sample.usp_Sample_Manage#1;view=GET /api/v1/Sample/GetSample Sample.usp_Sample_Manage#4'
Test-Check '16: the two file rules (one of the page, one of an action)' (($page[3].Rows | ForEach-Object { "$($_.Code):$($_.ActionCode)" }) -join ',') 'document:add,logo:'
Test-Check '16: the related page with its route and title' (($page[4].Rows | ForEach-Object { "$($_.RelatedPageCode)=$($_.RoutePath)=$($_.TitleEn)" }) -join ',') 'sample-other=/sample-other=Sample Other'
$missing = K @{ ActionId = 16; VersionId = $v1; PageCode = 'ghost' }
Test-Check '16: an unknown page gives five empty result sets' "$($missing.Count)/$($missing[0].Rows.Count)/$($missing[4].Rows.Count)" '5/0/0'
Test-Check '16: an unknown version gives no page row' (K @{ ActionId = 16; VersionId = 999999; PageCode = 'sample-registry' })[0].Rows.Count 0

# ---- 17 and 18 on a Draft -----------------------------------------------------------------------------------------------------------------------------------
$hashBefore = Invoke-Sql "SELECT CONVERT(varchar(64), ContentHash, 2) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'"
Test-Check '17: edit the staff text of one page of a Draft' (K @{ ActionId = 17; VersionId = $v1; PageCode = 'sample-registry'; TitleEs = 'Registro Editado'; PurposeEn = 'Edited purpose | with a pipe and a line break.'; PurposeEs = 'Proposito editado.'; UserId = 900 })[0].Rows[0].RowsAffected 1
Test-Check '17: the stored text is pack-safe and the Spanish title changed' (Invoke-Sql "SELECT CONCAT(TitleEs, '|', PurposeEn, '|', PurposeEs) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'") 'Registro Editado|Edited purpose / with a pipe and a line break.|Proposito editado.'
Test-Check '17: the pack was rendered again with the new text' (Invoke-Sql "SELECT PackText FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'").Split("`n")[0] 'P|/sample-registry|Sample Registry|Registro Editado|Sample Module|Edited purpose / with a pipe and a line break.'
Test-Check '17: the content hash changed' ($hashBefore -ne (Invoke-Sql "SELECT CONVERT(varchar(64), ContentHash, 2) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'")) 'True'
Test-Check '17: the English title, route and code are untouched' (Invoke-Sql "SELECT CONCAT(TitleEn, '|', RoutePath, '|', Code) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'") 'Sample Registry|/sample-registry|sample-registry'
Test-Check '17: a blank Spanish title keeps the current one, a blank purpose clears it' "$((K @{ ActionId = 17; VersionId = $v1; PageCode = 'sample-registry'; TitleEs = ''; PurposeEn = ''; PurposeEs = $null; UserId = 900 })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT CONCAT(TitleEs, '|', ISNULL(PurposeEn, N'<null>'), '|', ISNULL(PurposeEs, N'<null>')) FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'")" '1/Registro Editado|<null>|<null>'
[void](K @{ ActionId = 17; VersionId = $v1; PageCode = 'sample-registry'; TitleEs = 'Registro Editado'; PurposeEn = 'Lists and maintains the sample records of the diocese.'; PurposeEs = 'Lista y mantiene los registros de muestra.'; UserId = 900 })
Test-Check '17: an unknown page (-2)' (K @{ ActionId = 17; VersionId = $v1; PageCode = 'ghost'; TitleEs = 'x'; UserId = 900 })[0].Rows[0].RowsAffected -2
Test-Check '17: an unknown version (-1)' (K @{ ActionId = 17; VersionId = 999999; PageCode = 'sample-registry'; TitleEs = 'x'; UserId = 900 })[0].Rows[0].RowsAffected -1
Test-Check '17: three saves audited, with the staff user, before and after' ((Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'KnowledgePageEdited' AND BeforeJson IS NOT NULL AND AfterJson IS NOT NULL AND ChangedBy = 900") - $audit17) 3

Test-Check '18: raise the sensitivity of a field (0 to 2)' (K @{ ActionId = 18; VersionId = $v1; PageCode = 'sample-registry'; FieldCode = 'name'; Sensitivity = 2; UserId = 900 })[0].Rows[0].RowsAffected 1
Test-Check '18: the pack line of the field shows the new sensitivity' ((Invoke-Sql "SELECT PackText FROM AIAssistant.KnowledgePage WHERE VersionId = $v1 AND Code = N'sample-registry'").Split("`n") -contains 'F|Record Name|Text|r|100|2') 'True'
Test-Check '18: the same value again changes nothing (0)' (K @{ ActionId = 18; VersionId = $v1; PageCode = 'sample-registry'; FieldCode = 'name'; Sensitivity = 2; UserId = 900 })[0].Rows[0].RowsAffected 0
Test-Check '18: a value above 3 is refused (-3)' (K @{ ActionId = 18; VersionId = $v1; PageCode = 'sample-registry'; FieldCode = 'name'; Sensitivity = 4; UserId = 900 })[0].Rows[0].RowsAffected -3
Test-Check '18: an unknown field (-2)' (K @{ ActionId = 18; VersionId = $v1; PageCode = 'sample-registry'; FieldCode = 'ghost'; Sensitivity = 1; UserId = 900 })[0].Rows[0].RowsAffected -2
Test-Check '18: an unknown page (-2)' (K @{ ActionId = 18; VersionId = $v1; PageCode = 'ghost'; FieldCode = 'name'; Sensitivity = 1; UserId = 900 })[0].Rows[0].RowsAffected -2
Test-Check '18: an unknown version (-1)' (K @{ ActionId = 18; VersionId = 999999; PageCode = 'sample-registry'; FieldCode = 'name'; Sensitivity = 1; UserId = 900 })[0].Rows[0].RowsAffected -1
Test-Check '18: audited once (the no-change and refused calls wrote nothing)' ((Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'KnowledgeFieldSensitivity'") - $audit18) 1
[void](K @{ ActionId = 18; VersionId = $v1; PageCode = 'sample-registry'; FieldCode = 'name'; Sensitivity = 0; UserId = 900 })

# ---- publish version 1, then 17 and 18 refuse a Published version -------------------------------------------------------------------------------------------
$pub = (K @{ ActionId = 8; VersionId = $v1; UserId = 900 })[0].Rows[0]
Test-Check '8: version 1 is published' "$($pub.Id -eq $v1)/$($pub.VersionNumber)/$($pub.PageCount)/$($pub.TermCount)" 'True/1/3/1'
Test-Check '17: a Published version is never edited (-1)' (K @{ ActionId = 17; VersionId = $v1; PageCode = 'sample-registry'; TitleEs = 'x'; UserId = 900 })[0].Rows[0].RowsAffected -1
Test-Check '18: a Published version is never edited (-1)' (K @{ ActionId = 18; VersionId = $v1; PageCode = 'sample-registry'; FieldCode = 'name'; Sensitivity = 3; UserId = 900 })[0].Rows[0].RowsAffected -1

# ---- 15: copy the Published version into a new Draft ---------------------------------------------------------------------------------------------------------
$copy = (K @{ ActionId = 15; PortalCode = 'diocese'; BuildLabel = 'admin test 2'; UserId = 901 })[0].Rows[0]
$v2 = $copy.Id
Test-Check '15: a new Draft, version number 2, no existing Draft' "$($v2 -gt $v1)/$($copy.VersionNumber)/$([string]::IsNullOrEmpty($copy.ExistingDraftId))" 'True/2/True'
foreach ($t in @(@('KnowledgePage', 'VersionId'), @('KnowledgeEndpoint', 'VersionId'), @('KnowledgeTerm', 'VersionId'))) {
    $count1 = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.$($t[0]) WHERE $($t[1]) = $v1"
    $count2 = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.$($t[0]) WHERE $($t[1]) = $v2"
    Test-Check "15: $($t[0]) copied one for one" "$count2" "$count1"
}
foreach ($t in 'KnowledgeField', 'KnowledgeAction', 'KnowledgeFileRule', 'KnowledgeRelation') {
    $count1 = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.$t AS c INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = c.PageId WHERE p.VersionId = $v1"
    $count2 = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.$t AS c INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = c.PageId WHERE p.VersionId = $v2"
    Test-Check "15: $t copied one for one" "$count2" "$count1"
}
Test-Check '15: the parents were resolved inside the copy (own version, never the old pages)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage AS c INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = c.ParentId WHERE c.VersionId = $v2 AND p.VersionId = $v2") 2
Test-Check '15: the file rule of an action points to the action of the copied page' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgeFileRule AS f INNER JOIN AIAssistant.KnowledgeAction AS a ON a.Id = f.ActionId INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = f.PageId WHERE p.VersionId = $v2 AND a.PageId = p.Id AND a.Code = N'add'") 1
Test-Check '15: packs and hashes were copied (identical content hash per page)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.KnowledgePage AS a INNER JOIN AIAssistant.KnowledgePage AS b ON b.Code = a.Code AND b.VersionId = $v2 WHERE a.VersionId = $v1 AND a.ContentHash = b.ContentHash AND a.PackText = b.PackText") 3
Test-Check '15: audited with the source version' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'DraftCreated' AND RecordId = N'$v2' AND AfterJson LIKE N'%CopiedFromVersionId%' AND ChangedBy = 901") 1
Test-Check '15: a second Draft is refused (-2) and names the first' "$((K @{ ActionId = 15; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].Id)/$((K @{ ActionId = 15; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].ExistingDraftId)" "-2/$v2"
Test-Check '15: the Published version was not touched' (Invoke-Sql "SELECT CONCAT(Status, '|', PageCount) FROM AIAssistant.KnowledgeVersion WHERE Id = $v1") '2|3'

# ---- an untouched copy equals the Published version; publishing it is refused (-4) ----------------------------------------------------------------------
$diff = K @{ ActionId = 7; VersionId = $v2; PageNumber = 1; PageSize = 50 }
Test-Check '7: an untouched copy has no changed page and no changed term' "$($diff[0].Rows[0].PagesAdded)/$($diff[0].Rows[0].PagesChanged)/$($diff[0].Rows[0].PagesRemoved)/$($diff[0].Rows[0].PagesUnchanged)/$($diff[0].Rows[0].TermsAdded + $diff[0].Rows[0].TermsChanged + $diff[0].Rows[0].TermsRemoved)" '0/0/0/3/0'
Test-Check '8: an untouched copy is identical to the Published version (-4)' (K @{ ActionId = 8; VersionId = $v2; UserId = 900 })[0].Rows[0].Id -4

# ---- edit the copy: 17, 18, glossary 5 and 13, diff 7, changed lines 14 ------------------------------------------------------------------------------------
Test-Check '17 on the copy' (K @{ ActionId = 17; VersionId = $v2; PageCode = 'sample-registry'; TitleEs = 'Registro Revisado'; PurposeEn = 'Reviewed purpose of the registry.'; PurposeEs = 'Proposito revisado.'; UserId = 901 })[0].Rows[0].RowsAffected 1
Test-Check '18 on the copy (notes 3 to 2)' (K @{ ActionId = 18; VersionId = $v2; PageCode = 'sample-registry'; FieldCode = 'notes'; Sensitivity = 2; UserId = 901 })[0].Rows[0].RowsAffected 1
Test-Check '5: add a glossary term to the Draft' (K @{ ActionId = 5; VersionId = $v2; Json = '[{"termEn":"Matrimony","termEs":"Matrimonio","meaningEn":"The sacrament of marriage."}]' })[0].Rows[0].RowsAffected 1
Test-Check '13: the glossary of a Draft by version id lists its 2 terms' ((K @{ ActionId = 13; VersionId = $v2; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount) 2
Test-Check '13: the glossary by portal is still the Published one (1 term, never the Draft)' ((K @{ ActionId = 13; PortalCode = 'diocese'; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount) 1
Test-Check '13: the glossary of the Published version by its id (1 term)' ((K @{ ActionId = 13; VersionId = $v1; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount) 1
Test-Check '13: a glossary search by version id (prefix of the Spanish term)' ((K @{ ActionId = 13; VersionId = $v2; Search = 'Matri'; PageNumber = 1; PageSize = 10 })[0].Rows[0].TermEn) 'Matrimony'
$diff = K @{ ActionId = 7; VersionId = $v2; PageNumber = 1; PageSize = 50 }
Test-Check '7: one changed page and one added term' "$($diff[0].Rows[0].PagesChanged)/$($diff[0].Rows[0].PagesUnchanged)/$($diff[0].Rows[0].TermsAdded)/$($diff[2].Rows[0].TotalCount)/$($diff[1].Rows[0].PageCode)/$($diff[1].Rows[0].Change)" '1/2/1/1/sample-registry/Changed'
$lines = (K @{ ActionId = 14; VersionId = $v2; PageCode = 'sample-registry' })[0].Rows | ForEach-Object { "$($_.Change): $($_.Line)" }
Test-Check '14: the changed lines (title line and the field line, added and removed)' (($lines | Sort-Object) -join ' || ') ((@(
        'Added: F|Private Notes|Text|o|2000|2', 'Added: P|/sample-registry|Sample Registry|Registro Revisado|Sample Module|Reviewed purpose of the registry.',
        'Removed: F|Private Notes|Text|o|2000|3', 'Removed: P|/sample-registry|Sample Registry|Registro Editado|Sample Module|Lists and maintains the sample records of the diocese.') | Sort-Object) -join ' || ')

# ---- 10 by version id --------------------------------------------------------------------------------------------------------------------------------------------
$one = K @{ ActionId = 10; VersionId = $v2; PageNumber = 1; PageSize = 10 }
Test-Check '10: one version by id (the Draft)' "$($one[0].Rows.Count)/$($one[0].Rows[0].Status)/$($one[1].Rows[0].TotalCount)" '1/1/1'
Test-Check '10: an unknown version id gives no row and a total of 0' "$((K @{ ActionId = 10; VersionId = 999999; PageNumber = 1; PageSize = 10 })[0].Rows.Count)/$((K @{ ActionId = 10; VersionId = 999999; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount)" '0/0'
Test-Check '10: without a version id the list is as before (both versions of the portal)' ((K @{ ActionId = 10; PortalCode = 'diocese'; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount) 2

# ---- publish the copy ----------------------------------------------------------------------------------------------------------------------------------------------
$pub2 = (K @{ ActionId = 8; VersionId = $v2; UserId = 901 })[0].Rows[0]
Test-Check '8: the edited copy is published, version 1 is its previous version' "$($pub2.Id -eq $v2)/$($pub2.PreviousVersionId -eq $v1)/$($pub2.PageCount)/$($pub2.TermCount)" 'True/True/3/2'
Test-Check '8: version 1 is archived, version 2 is the only Published one' (Invoke-Sql "SELECT CONCAT((SELECT Status FROM AIAssistant.KnowledgeVersion WHERE Id = $v1), '|', (SELECT Status FROM AIAssistant.KnowledgeVersion WHERE Id = $v2), '|', PublishedBy) FROM AIAssistant.KnowledgeVersion WHERE Id = $v2") '3|2|901'
$hot = (K @{ ActionId = 9; PortalCode = 'diocese'; RoutePath = '/sample-registry' })[0].Rows[0]
Test-Check '9: the hot read returns the edited page of the new Published version' "$($hot.VersionId -eq $v2)/$($hot.PackText.Split("`n")[0])" "True/P|/sample-registry|Sample Registry|Registro Revisado|Sample Module|Reviewed purpose of the registry."
Test-Check '9: the field line of the hot read carries the staff sensitivity' (($hot.PackText.Split("`n")) -contains 'F|Private Notes|Text|o|2000|2') 'True'
Test-Check '15: after the publish a new copy can be made again (version 3)' (K @{ ActionId = 15; PortalCode = 'diocese'; UserId = 900 })[0].Rows[0].VersionNumber 3
Test-Check '12: and discarded' (K @{ ActionId = 12; VersionId = (Invoke-Sql "SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = N'diocese' AND Status = 1"); UserId = 900 })[0].Rows[0].RowsAffected 1

# ---- the earlier actions still answer as before -------------------------------------------------------------------------------------------------------------
Test-Throws 'ActionId 3 is still reserved' { K @{ ActionId = 3; VersionId = $v1 } }
Test-Throws 'an unknown ActionId (19) still throws' { K @{ ActionId = 19 } }
Test-Check '10: the old call shape (no version id) lists all versions of the portal and sorts by version number' ((K @{ ActionId = 10; PortalCode = 'diocese'; SortBy = 'VersionNumber'; SortDescending = 1; PageNumber = 1; PageSize = 10 })[0].Rows[0].VersionNumber) 3

Write-Host ''
if ($script:failures -eq 0) { Write-Host "ALL $($script:checks) CHECKS PASSED" -ForegroundColor Green } else { Write-Host "$($script:failures) of $($script:checks) CHECKS FAILED" -ForegroundColor Red; exit 1 }
$connection.Close()
