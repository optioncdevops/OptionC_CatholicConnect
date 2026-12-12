# AIAssistant token savings, stage 1 and the review fixes of stage 5b: behaviour checks of scripts 029 (tables), 031 (usp_Faq_Manage, usp_Faq_Lookup), 032 (usp_QuestionStat_Manage: first writer wins), 033 and 037 (usp_Retention_Manage ActionIds 4, 5 and 6) and 038 (the prefix-search indexes),
# against a SCRATCH database: every ActionId (success, not found, duplicate, invalid, reserved, unknown), the lookup (exact, page preferred over every page, language, status, needs review),
# the statistics (upsert, samples, promote, dismiss), the retention of the samples, the usage-row constraint, and a plan and timing check at 100,000 question rows and 5,000 phrases (rolled back).
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 028 and 029, 031, 032, 033, 037, 038 with
#                sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aiassistant_scratch -i <script>   (run every script twice).
#                The FAQ scripts need the knowledge catalog (016), so the database is aiassistant_scratch (aiadmin_scratch has no 016).
# Run:           powershell -NoProfile -File db-test-faq.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine: it removes its own rows first)
# SAFETY: the script DELETES the FAQ and question statistic rows and the test rows of the donor and seminary knowledge versions, so it refuses any database whose name does not end in "_scratch".
# All data it invents is fake. Keys here are SHA-256 of a test text, not the normalization of the service (that is covered by the xUnit tests of AIFaqMatcher).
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

function Invoke-Sql([string]$Text) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Text
    $command.CommandTimeout = 600
    return $command.ExecuteScalar()
}

function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red }
    else { Write-Host "ok    $Name" }
}

function Test-Throws([string]$Name, [scriptblock]$Block) {
    $script:checks++
    try { & $Block | Out-Null; $script:failures++; Write-Host "FAIL  $Name  (no error)" -ForegroundColor Red }
    catch { Write-Host "ok    $Name" }
}

function Get-Key([string]$Text) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    return -join ($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Text)) | ForEach-Object { $_.ToString('x2') })
}

# The phrase set JSON the service builds: the canonical question first, then the other phrasings (key = the key of the text, token set = its words, sorted).
function New-Phrases([string]$Question, [string[]]$Others) {
    $items = @()
    foreach ($text in (@($Question) + $Others)) {
        $words = ($text.ToLowerInvariant() -replace '[^a-z0-9 ]', ' ').Split(' ', [System.StringSplitOptions]::RemoveEmptyEntries) | Sort-Object -Unique
        $items += [pscustomobject]@{ PhraseText = $text; PhraseKey = (Get-Key $text.ToLowerInvariant()); TokenSet = ($words -join ' ') }
    }
    return (ConvertTo-Json -InputObject @($items) -Compress)
}

function Add-Faq([hashtable]$Over) {
    $p = @{ ActionId = 1; PortalCode = 'seminary'; RoutePath = $null; Language = 'en'; QuestionText = 'How do I add a family'; AnswerText = 'Open Families and choose Add.'; EstimatedTokensSaved = $null; UserId = 900 }
    foreach ($k in $Over.Keys) { $p[$k] = $Over[$k] }
    if (-not $p.ContainsKey('QuestionKeyHex')) { $p['QuestionKeyHex'] = Get-Key $p['QuestionText'].ToLowerInvariant() }
    if (-not $p.ContainsKey('PhrasesJson')) { $p['PhrasesJson'] = New-Phrases $p['QuestionText'] @() }
    return (Invoke-Proc 'AIAssistant.usp_Faq_Manage' $p)[0].Rows[0].Id
}

function Edit-Faq([int]$Id, [hashtable]$Over) {
    $p = @{ ActionId = 2; Id = $Id; RoutePath = $null; Language = 'en'; QuestionText = 'How do I add a family'; AnswerText = 'Open Families and choose Add.'; EstimatedTokensSaved = $null; UserId = 901 }
    foreach ($k in $Over.Keys) { $p[$k] = $Over[$k] }
    if (-not $p.ContainsKey('QuestionKeyHex')) { $p['QuestionKeyHex'] = Get-Key $p['QuestionText'].ToLowerInvariant() }
    if (-not $p.ContainsKey('PhrasesJson')) { $p['PhrasesJson'] = New-Phrases $p['QuestionText'] @() }
    return (Invoke-Proc 'AIAssistant.usp_Faq_Manage' $p)[0].Rows[0].RowsAffected
}

function Set-FaqStatus([int]$Id, [int]$Status) { return (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 6; Id = $Id; Status = $Status; UserId = 902 })[0].Rows[0].RowsAffected }

function Find-Exact([string]$Portal, $Route, [string]$Language, [string]$Text) { return , (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 1; PortalCode = $Portal; RoutePath = $Route; Language = $Language; PhraseKeyHex = (Get-Key $Text.ToLowerInvariant()) })[0] }

function Add-Stat([hashtable]$Over) {
    $p = @{ ActionId = 1; PortalCode = 'seminary'; RoutePath = $null; Language = 'en'; QuestionKeyHex = (Get-Key 'stat one'); SampleQuestion = $null; SampleAnswer = $null; SampleTokenSet = $null; AnswerSource = 1 }
    foreach ($k in $Over.Keys) { $p[$k] = $Over[$k] }
    return (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' $p)[0].Rows[0].Id
}

function Get-Stat([long]$Id) { return (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 4; Id = $Id })[0].Rows[0] }

# ---- clean start (only this harness's rows: the FAQ tables and the test versions of the donor and seminary portals) -----------------------------------------
[void](Invoke-Sql "DELETE FROM AIAssistant.AssistantRequest WHERE Source = 2")
[void](Invoke-Sql "DELETE FROM AIAssistant.QuestionStat")
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqPhrase")
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqEntry")
[void](Invoke-Sql "DELETE FROM AIAssistant.KnowledgePage WHERE VersionId IN (SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'seminary')")
[void](Invoke-Sql "DELETE FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'seminary'")

# ---- 0. the tables, the indexes and the constraints (script 029) ----------------------------------------------------------------------------------------
$names = 'FaqEntry', 'FaqPhrase', 'QuestionStat'
Test-Check 'tables: FaqEntry, FaqPhrase and QuestionStat exist' (@($names | Where-Object { Invoke-Sql "SELECT OBJECT_ID(N'AIAssistant.$_', N'U')" } | Where-Object { $_ }).Count) 3
foreach ($ix in @('UX_FaqEntry_Scope_Question', 'IX_FaqEntry_Active', 'IX_FaqEntry_PortalStatus', 'IX_FaqPhrase_PhraseKey', 'UX_FaqPhrase_Faq_Key', 'UX_QuestionStat_Scope_Key', 'IX_QuestionStat_Top', 'IX_QuestionStat_SampleSetAt', 'IX_QuestionStat_Singleton', 'IX_QuestionStat_SampleQuestion', 'IX_FaqEntry_QuestionText', 'IX_QuestionStat_PromotedFaqId')) {
    Test-Check "index $ix exists" (Invoke-Sql "SELECT COUNT(1) FROM sys.indexes WHERE name = N'$ix'") 1
}
Test-Check 'AssistantRequest has Source (default 1) and SavedTokens (default 0)' "$(Invoke-Sql "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.AssistantRequest') AND name IN (N'Source', N'SavedTokens') AND is_nullable = 0")" 2
Test-Check 'QuestionStat has no user, account or tenant column (privacy)' (Invoke-Sql "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.QuestionStat') AND (name LIKE N'%User%' OR name LIKE N'%Account%' OR name LIKE N'%Tenant%' OR name LIKE N'%Diocese%' OR name LIKE N'%Parish%')") 0

# ---- 1. usp_Faq_Manage: add (1), get (4), update (2), status (6), reserved (3) -------------------------------------------------------------------------------
$q1 = 'How do I add a family'
$f1 = Add-Faq @{ QuestionText = $q1; PhrasesJson = (New-Phrases $q1 @('How can I add a new family', 'Add family')) }
Test-Check 'add: returns the new id' ($f1 -gt 0) $true
$one = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $f1 }
Test-Check 'get one: a Draft with no hits and no knowledge version (the portal has none published)' "$($one[0].Rows[0].Status)/$($one[0].Rows[0].HitCount)/$($one[0].Rows[0].KnowledgeVersionNumber -is [DBNull])/$($one[0].Rows[0].NeedsReview)" '1/0/True/False'
Test-Check 'get one: the three phrases, the canonical question first' "$($one[1].Rows.Count)/$($one[1].Rows[0].IsCanonical)/$($one[1].Rows[0].PhraseText)" '3/True/How do I add a family'
Test-Check 'get one: the audit columns (created by the staff user, not updated)' "$($one[0].Rows[0].CreatedBy)/$($one[0].Rows[0].UpdatedBy -is [DBNull])" '900/True'
Test-Check 'get one: an unknown entry gives no row' (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = 999999 })[0].Rows.Count 0
Test-Check 'add: the same question in the same portal, page and language -> -2' (Add-Faq @{ QuestionText = $q1 }) -2
Test-Check 'add: the same question in another language is allowed' ((Add-Faq @{ QuestionText = $q1; Language = 'es' }) -gt 0) $true
Test-Check 'add: the same question for a page is allowed' ((Add-Faq @{ QuestionText = $q1; RoutePath = '/families' }) -gt 0) $true
Test-Check 'add: a duplicate for a page is refused too (-2)' (Add-Faq @{ QuestionText = $q1; RoutePath = '/families' }) -2
Test-Check 'add: an unknown portal -> -1' (Add-Faq @{ PortalCode = 'nowhere'; QuestionText = 'Another question' }) -1
Test-Check 'add: a phrase set without the canonical question -> -4' (Add-Faq @{ QuestionText = 'Question without key'; PhrasesJson = (New-Phrases 'Some other text' @()) }) -4
Test-Check 'add: a phrase set that is not JSON -> -4' (Add-Faq @{ QuestionText = 'Question bad json'; PhrasesJson = 'not json' }) -4
Test-Check 'add: an empty phrase set -> -4' (Add-Faq @{ QuestionText = 'Question empty set'; PhrasesJson = '[]' }) -4
Test-Check 'add: a phrase another entry of the same scope uses -> -3' (Add-Faq @{ QuestionText = 'Where do I register a household'; PhrasesJson = (New-Phrases 'Where do I register a household' @('Add family')) }) -3
$f2 = Add-Faq @{ QuestionText = 'Where do I register a household'; PhrasesJson = (New-Phrases 'Where do I register a household' @('Add family')); Language = 'es' }
Test-Check 'add: the same phrase in another language is not a conflict' ($f2 -gt 0) $true
Test-Check 'add: stamped with no knowledge version while the portal has none' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqEntry WHERE KnowledgeVersionNumber IS NOT NULL") 0

Test-Check 'update: success' (Edit-Faq $f1 @{ QuestionText = $q1; AnswerText = 'Open Families, choose Add and fill the form.'; EstimatedTokensSaved = 700; PhrasesJson = (New-Phrases $q1 @('Add family', 'Register a family')) }) 1
$after = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $f1 }
Test-Check 'update: the answer, the estimate and the audit columns changed' "$($after[0].Rows[0].AnswerText)/$($after[0].Rows[0].EstimatedTokensSaved)/$($after[0].Rows[0].UpdatedBy)/$($after[0].Rows[0].UpdatedAt -isnot [DBNull])" 'Open Families, choose Add and fill the form./700/901/True'
Test-Check 'update: the phrases were replaced as a set' "$($after[1].Rows.Count)/$((@($after[1].Rows | ForEach-Object { $_.PhraseText }) -contains 'Register a family'))/$((@($after[1].Rows | ForEach-Object { $_.PhraseText }) -contains 'How can I add a new family'))" '3/True/False'
Test-Check 'update: an unknown entry -> -1' (Edit-Faq 999999 @{}) -1
Test-Check 'update: a question that exists in the scope -> -2' (Edit-Faq $f1 @{ QuestionText = $q1; Language = 'es' }) -2
Test-Check 'update: a phrase another entry uses -> -3' (Edit-Faq $f1 @{ QuestionText = 'Brand new question text'; PhrasesJson = (New-Phrases 'Brand new question text' @('Add family')); Language = 'es' }) -3
Test-Check 'update: an invalid phrase set -> -4' (Edit-Faq $f1 @{ QuestionText = $q1; PhrasesJson = '[]' }) -4
Test-Check 'update: the page and language can change' (Edit-Faq $f1 @{ QuestionText = $q1; RoutePath = '/households'; Language = 'en'; EstimatedTokensSaved = 700; PhrasesJson = (New-Phrases $q1 @('Add family', 'Register a family')) }) 1
Test-Check 'update: the portal never changes' (Invoke-Sql "SELECT PortalCode FROM AIAssistant.FaqEntry WHERE Id = $f1") 'seminary'
Test-Throws 'reserved: an entry is never deleted (ActionId 3 ends in THROW)' { Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 3; Id = $f1 } }
Test-Throws 'unknown ActionId ends in THROW (usp_Faq_Manage)' { Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 99 } }

Test-Check 'status: Draft -> Active' (Set-FaqStatus $f1 2) 1
Test-Check 'status: the same status writes nothing (0)' (Set-FaqStatus $f1 2) 0
Test-Check 'status: an unknown entry -> -1' (Set-FaqStatus 999999 2) -1
Test-Check 'status: the status column and the audit' "$(Invoke-Sql "SELECT Status FROM AIAssistant.FaqEntry WHERE Id = $f1")/$(Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.FaqEntry WHERE Id = $f1")" '2/902'
Test-Throws 'status: the table refuses a status outside 1 to 4' { Invoke-Sql "UPDATE AIAssistant.FaqEntry SET Status = 9 WHERE Id = $f1" }
Test-Throws 'status: the table refuses an Active entry with no answer' { Invoke-Sql "UPDATE AIAssistant.FaqEntry SET AnswerText = N'' WHERE Id = $f1" }

# retire an entry, add another with its phrase, then try to bring the first back: the phrase would be used by two entries (-3)
$r1 = Add-Faq @{ QuestionText = 'Retired question one'; PhrasesJson = (New-Phrases 'Retired question one' @('Shared retired phrase')) }
[void](Set-FaqStatus $r1 4)
$r2 = Add-Faq @{ QuestionText = 'Second question two'; PhrasesJson = (New-Phrases 'Second question two' @('Shared retired phrase')) }
Test-Check 'add: a phrase used only by a Retired entry may be used again' ($r2 -gt 0) $true
Test-Check 'status: leaving Retired when a phrase is now used by another entry -> -3' (Set-FaqStatus $r1 1) -3
[void](Set-FaqStatus $r2 4)
Test-Check 'status: leaving Retired when nothing conflicts' (Set-FaqStatus $r1 1) 1

# ---- 2. the knowledge-version link: NeedsReview is computed, never written ---------------------------------------------------------------------------------
[void](Invoke-Sql "INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, BuildLabel) VALUES ('seminary', 1, 2, N'faq test v1')")
$v1 = Add-Faq @{ QuestionText = 'Version one question'; AnswerText = 'Answer written against version one.' }
Test-Check 'add: stamped with the current Published version (1)' (Invoke-Sql "SELECT KnowledgeVersionNumber FROM AIAssistant.FaqEntry WHERE Id = $v1") 1
[void](Set-FaqStatus $v1 2)
Test-Check 'needs review: not flagged while the portal still has version 1' (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $v1 })[0].Rows[0].NeedsReview False
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgeVersion SET Status = 3 WHERE PortalCode = 'seminary' AND VersionNumber = 1")
[void](Invoke-Sql "INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, BuildLabel) VALUES ('seminary', 2, 2, N'faq test v2')")
$flag = (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $v1 })[0].Rows[0]
Test-Check 'needs review: flagged once version 2 is Published (written against 1, current 2)' "$($flag.NeedsReview)/$($flag.KnowledgeVersionNumber)/$($flag.CurrentKnowledgeVersionNumber)" 'True/1/2'
Test-Check 'needs review: the data is not changed (Status still Active)' (Invoke-Sql "SELECT Status FROM AIAssistant.FaqEntry WHERE Id = $v1") 2
Test-Check 'needs review: a flagged entry STILL answers (the lookup does not filter on the version)' (Find-Exact 'seminary' $null 'en' 'Version one question').Rows.Count 1
$flagList = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PortalCode = 'seminary'; NeedsReview = 1; PageNumber = 1; PageSize = 20 }
Test-Check 'needs review: the list filter returns the flagged Active entries (the older Draft and Active entries with no version count too)' ((@($flagList[0].Rows | ForEach-Object { $_.Id }) -contains $v1)) True
Test-Check 'needs review: the list flag column and the total count agree' "$($flagList[0].Rows.Count)/$($flagList[1].Rows[0].TotalCount)" "$($flagList[0].Rows.Count)/$($flagList[0].Rows.Count)"
Test-Check 'needs review: a Draft is never flagged' (@((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PortalCode = 'seminary'; Status = 1; NeedsReview = 1; PageNumber = 1; PageSize = 20 })[0].Rows).Count) 0
Test-Check 'update stamps the current version and clears the flag' "$(Edit-Faq $v1 @{ QuestionText = 'Version one question'; AnswerText = 'Reviewed against version two.' })/$((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $v1 })[0].Rows[0].NeedsReview)/$((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $v1 })[0].Rows[0].KnowledgeVersionNumber)" '1/False/2'

# ---- 3. usp_Faq_Manage 5: the list --------------------------------------------------------------------------------------------------------------------------
$all = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 100 }
$total = [int]$all[1].Rows[0].TotalCount
Test-Check 'list: two result sets, the page and the total count' "$($all.Count)/$($all[0].Rows.Count -eq $total)" '2/True'
$page = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PageNumber = 2; PageSize = 3 }
Test-Check 'list: server paging (page 2 of 3 rows) keeps the total' "$($page[0].Rows.Count)/$($page[1].Rows[0].TotalCount)" "3/$total"
Test-Check 'list: newest first by default (descending ids)' ($all[0].Rows[0].Id -gt $all[0].Rows[1].Id) True
Test-Check 'list: filter by language' (@((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; Language = 'es'; PageNumber = 1; PageSize = 100 })[0].Rows | Where-Object { $_.Language -ne 'es' }).Count) 0
Test-Check 'list: filter by page' (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; RoutePath = '/households'; PageNumber = 1; PageSize = 100 })[1].Rows[0].TotalCount 1
Test-Check 'list: filter by status and portal' (@((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PortalCode = 'seminary'; Status = 4; PageNumber = 1; PageSize = 100 })[0].Rows | Where-Object { $_.Status -ne 4 }).Count) 0
Test-Check 'list: search is a prefix of the question' (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; Search = 'Version one'; PageNumber = 1; PageSize = 100 })[1].Rows[0].TotalCount 1
Test-Check 'list: no answer text in the list columns' ((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 5 })[0].Columns.Contains('AnswerText')) False
Test-Check 'list: sort by HitCount descending is accepted' ((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; SortBy = 'HitCount'; SortDescending = 1; PageNumber = 1; PageSize = 5 })[0].Rows.Count -gt 0) True
Test-Check 'list: the phrase count column' (Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; Search = 'How do I add'; RoutePath = '/households'; Language = 'en'; PageNumber = 1; PageSize = 5 })[0].Rows[0].PhraseCount 3
Test-Check 'list: an unknown sort column falls back to the default order (no error)' ((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; SortBy = 'Nope; DROP'; PageNumber = 1; PageSize = 5 })[0].Rows.Count -gt 0) True

# ---- 4. usp_Faq_Lookup 1, 2, 3: the chat's reads ------------------------------------------------------------------------------------------------------------
Test-Check 'lookup exact: an Active entry is found by the key of one of its phrases' (Find-Exact 'seminary' '/households' 'en' 'Register a family').Rows.Count 1
$hit = (Find-Exact 'seminary' '/households' 'en' 'Add family').Rows[0]
Test-Check 'lookup exact: the answer, the page, the language and the estimate come back' "$($hit.Id -eq $f1)/$($hit.RoutePath)/$($hit.Language)/$($hit.EstimatedTokensSaved)/$($hit.AnswerText.Length -gt 0)" 'True//households/en/700/True'
Test-Check 'lookup exact: an entry of a page does not answer on another page' (Find-Exact 'seminary' '/other' 'en' 'Add family').Rows.Count 0
Test-Check 'lookup exact: an entry of a page does not answer when the user is on no page' (Find-Exact 'seminary' $null 'en' 'Add family').Rows.Count 0
Test-Check 'lookup exact: the language is part of the match (an English phrase never finds a Spanish chat answer)' (Find-Exact 'seminary' '/households' 'es' 'Register a family').Rows.Count 0
Test-Check 'lookup exact: the portal is part of the match' (Find-Exact 'donor' '/households' 'en' 'Register a family').Rows.Count 0
Test-Check 'lookup exact: a Draft is not returned' "$((Set-FaqStatus $f1 1))/$((Find-Exact 'seminary' '/households' 'en' 'Register a family').Rows.Count)" '1/0'
Test-Check 'lookup exact: Needs Review (set by hand) is not returned' "$((Set-FaqStatus $f1 3))/$((Find-Exact 'seminary' '/households' 'en' 'Register a family').Rows.Count)" '1/0'
Test-Check 'lookup exact: Retired is not returned' "$((Set-FaqStatus $f1 4))/$((Find-Exact 'seminary' '/households' 'en' 'Register a family').Rows.Count)" '1/0'
[void](Set-FaqStatus $f1 2)
Test-Check 'lookup exact: Active again is returned' (Find-Exact 'seminary' '/households' 'en' 'Register a family').Rows.Count 1

# the entry of the page is preferred over the entry of every page, even when the other is used more
$w = Add-Faq @{ QuestionText = 'Where is the report'; AnswerText = 'Portal-wide answer.'; PhrasesJson = (New-Phrases 'Where is the report' @('Report location')) }
$p = Add-Faq @{ QuestionText = 'Where is the page report'; RoutePath = '/reports'; AnswerText = 'Page answer.'; PhrasesJson = (New-Phrases 'Where is the page report' @('Report location')) }
[void](Set-FaqStatus $w 2); [void](Set-FaqStatus $p 2)
[void](Invoke-Sql "UPDATE AIAssistant.FaqEntry SET HitCount = 500 WHERE Id = $w")
Test-Check 'lookup exact: on the page the entry of the page wins over the portal-wide entry' (Find-Exact 'seminary' '/reports' 'en' 'Report location').Rows[0].AnswerText 'Page answer.'
Test-Check 'lookup exact: on another page the portal-wide entry answers' (Find-Exact 'seminary' '/elsewhere' 'en' 'Report location').Rows[0].AnswerText 'Portal-wide answer.'
Test-Check 'lookup exact: with no page the portal-wide entry answers' (Find-Exact 'seminary' $null 'en' 'Report location').Rows[0].AnswerText 'Portal-wide answer.'
Test-Check 'lookup exact: an unknown key gives no row' (Find-Exact 'seminary' '/reports' 'en' 'completely unknown').Rows.Count 0
Test-Check 'lookup exact: a key that is not hex gives no row and no error' (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 1; PortalCode = 'seminary'; RoutePath = $null; Language = 'en'; PhraseKeyHex = ('z' * 64) })[0].Rows.Count 0

$cand = Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 2; PortalCode = 'seminary'; RoutePath = '/reports'; Language = 'en'; MaxCandidates = 200 }
Test-Check 'candidates: only Active phrases of the portal, language and page or every page' "$((@($cand[0].Rows | Where-Object { $_.RoutePath -isnot [DBNull] -and $_.RoutePath -ne '/reports' }).Count))" 0
Test-Check 'candidates: the phrases of the page come first, then the portal-wide ones' "$($cand[0].Rows[0].RoutePath)" '/reports'
Test-Check 'candidates: a Draft entry is not a candidate' (@($cand[0].Rows | Where-Object { $_.FaqId -eq $f2 }).Count) 0
Test-Check 'candidates: the token set comes back for the overlap match' ((@($cand[0].Rows | Where-Object { $_.TokenSet -like '*report*' }).Count -gt 0)) True
Test-Check 'candidates: the cap is applied' (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 2; PortalCode = 'seminary'; RoutePath = '/reports'; Language = 'en'; MaxCandidates = 2 })[0].Rows.Count 2
Test-Check 'candidates: the portal is part of the match (an entry of one portal is never a candidate for another portal, the isolation of the diocese and parish chats)' (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 2; PortalCode = 'donor'; RoutePath = '/reports'; Language = 'en'; MaxCandidates = 200 })[0].Rows.Count 0
Test-Check 'candidates and exact match: no portal given matches nothing' "$((Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 2; PortalCode = $null; RoutePath = '/reports'; Language = 'en'; MaxCandidates = 200 })[0].Rows.Count)/$((Find-Exact $null '/households' 'en' 'Register a family').Rows.Count)" '0/0'
$byId = Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 3; PortalCode = 'seminary'; Language = 'en'; Id = $p }
Test-Check 'entry by id: the Active entry of the portal and language' "$($byId[0].Rows.Count)/$($byId[0].Rows[0].AnswerText)" '1/Page answer.'
Test-Check 'entry by id: another language gives no row' (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 3; PortalCode = 'seminary'; Language = 'es'; Id = $p })[0].Rows.Count 0
Test-Check 'entry by id: another portal gives no row' (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 3; PortalCode = 'donor'; Language = 'en'; Id = $p })[0].Rows.Count 0
Test-Check 'entry by id: a Draft gives no row' (Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 3; PortalCode = 'seminary'; Language = 'es'; Id = $f2 })[0].Rows.Count 0
Test-Throws 'unknown ActionId ends in THROW (usp_Faq_Lookup)' { Invoke-Proc 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 99 } }

# ---- 5. usp_Faq_Manage 7: record an answer from the FAQ (hit counters and the usage row) --------------------------------------------------------------------
$account = Invoke-Sql "SELECT TOP (1) Id FROM AIAssistant.TenantAiAccount ORDER BY Id"
if ($null -eq $account -or $account -is [DBNull]) {
    $account = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 1; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'Faq test'; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
}
$userId = [int](Invoke-Sql "SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id")
$conv = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $account; UserId = $userId; Language = 'en'; Title = 'faq test' })[0].Rows[0].Id
$rec = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 7; Id = $f1; AccountId = $account; UserId = $userId; ConversationId = $conv; LatencyMs = 12; SavedTokens = 700 }
$reqId = $rec[0].Rows[0].RequestId
Test-Check 'hit: returns the usage row' ($reqId -gt 0) True
$row = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 4; RequestId = $reqId }
Test-Check 'hit: the usage row is a FAQ row with no key, provider or model' "$(Invoke-Sql "SELECT Source FROM AIAssistant.AssistantRequest WHERE Id = $reqId")/$($row[0].Rows[0].CredentialId -is [DBNull])/$($row[0].Rows[0].ProviderId -is [DBNull])/$($row[0].Rows[0].ModelId -is [DBNull])/$($row[0].Rows[0].KeySource -is [DBNull])" '2/True/True/True/True'
Test-Check 'hit: not billable, outcome OK, all token counts 0, cost 0 (not "unpriced")' "$($row[0].Rows[0].IsBillable)/$($row[0].Rows[0].Outcome)/$($row[0].Rows[0].InputTokens)/$($row[0].Rows[0].OutputTokens)/$($row[0].Rows[0].CacheReadTokens)/$($row[0].Rows[0].CacheWriteTokens)/$($row[0].Rows[0].WeightedTokens)/$([int]$row[0].Rows[0].Cost)" 'False/1/0/0/0/0/0/0'
Test-Check 'hit: SavedTokens = the estimate' (Invoke-Sql "SELECT SavedTokens FROM AIAssistant.AssistantRequest WHERE Id = $reqId") 700
[void](Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 7; Id = $f1; AccountId = $account; UserId = $userId; ConversationId = $conv; LatencyMs = 8; SavedTokens = 300 })
$counters = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $f1 }
Test-Check 'hit: HitCount 2, SavedTokensTotal 1000 and LastHitAt set' "$($counters[0].Rows[0].HitCount)/$($counters[0].Rows[0].SavedTokensTotal)/$($counters[0].Rows[0].LastHitAt -isnot [DBNull])" '2/1000/True'
Test-Check 'hit: an unknown entry writes nothing and returns -1' "$((Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 7; Id = 999999; AccountId = $account; UserId = $userId; ConversationId = $conv; LatencyMs = 1; SavedTokens = 1 })[0].Rows[0].RequestId)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE Source = 2")" '-1/2'
Test-Throws 'usage row: the table refuses a FAQ row that is billable' { Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, IsBillable, Outcome, Source) VALUES ($account, $userId, 1, 1, 2)" }
Test-Throws 'usage row: the table refuses a FAQ row with tokens' { Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, InputTokens, Outcome, Source) VALUES ($account, $userId, 5, 1, 2)" }
Test-Throws 'usage row: the table refuses an unknown source' { Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, Outcome, Source) VALUES ($account, $userId, 1, 3)" }
Test-Check 'usage row: an ordinary model row (Source 1) keeps its shape' (Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, IsBillable, InputTokens, Outcome) VALUES ($account, $userId, 1, 5, 1); SELECT CAST(Source AS int) FROM AIAssistant.AssistantRequest WHERE Id = SCOPE_IDENTITY()") 1
[void](Invoke-Sql "DELETE FROM AIAssistant.AssistantRequest WHERE Source = 1 AND InputTokens = 5 AND CredentialId IS NULL")
Test-Check 'usage list: a FAQ row is listed with no price shortfall (the usage page needs no change)' ((Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; AccountId = $account; PageNumber = 1; PageSize = 5 })[0].Rows.Count -gt 0) True

# ---- 6. usp_QuestionStat_Manage: record (1), dismiss (2), get (4), list (5), promote (6), reserved (3) -----------------------------------------------------
[void](Invoke-Sql "INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs) SELECT Id, N'families', 1, N'/families', N'Families', N'Familias' FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'seminary' AND Status = 2")
$k1 = Get-Key 'how do i add a family'
$s1 = Add-Stat @{ QuestionKeyHex = $k1; SampleQuestion = 'How do I add a family?'; SampleAnswer = 'Open Families and choose Add.'; SampleTokenSet = 'add family how'; AnswerSource = 1; RoutePath = '/families' }
Test-Check 'stat record: a new row' ($s1 -gt 0) True
$st = Get-Stat $s1
Test-Check 'stat record: counts 1 / 1 / 0, the page and the samples' "$($st.AskCount)/$($st.ModelAnswerCount)/$($st.FaqHitCount)/$($st.RoutePath)/$($st.SampleQuestion)/$($st.SampleAnswer)" '1/1/0//families/How do I add a family?/Open Families and choose Add.'
$sameRow = Add-Stat @{ QuestionKeyHex = $k1; SampleQuestion = 'how do I add a family'; SampleAnswer = 'A newer model answer.'; SampleTokenSet = 'add family how'; AnswerSource = 1; RoutePath = '/families' }
$st = Get-Stat $s1
Test-Check 'stat record: the same key updates the same row and counts it; FIRST WRITER WINS: a later model answer does NOT overwrite the sample' "$($sameRow -eq $s1)/$($st.AskCount)/$($st.ModelAnswerCount)/$($st.SampleQuestion)/$($st.SampleAnswer)" 'True/2/2/How do I add a family?/Open Families and choose Add.'
[void](Add-Stat @{ QuestionKeyHex = $k1; AnswerSource = 2; RoutePath = '/families'; SampleQuestion = 'a FAQ hit must not overwrite' })
$st = Get-Stat $s1
Test-Check 'stat record: a FAQ hit counts but does not overwrite the sample' "$($st.AskCount)/$($st.FaqHitCount)/$($st.SampleQuestion)/$($st.SampleAnswer)" '3/1/How do I add a family?/Open Families and choose Add.'
Test-Check 'stat record: a NULL sample leaves the sample as it is' "$((Add-Stat @{ QuestionKeyHex = $k1; AnswerSource = 1; RoutePath = '/families' }) -eq $s1)/$((Get-Stat $s1).SampleAnswer)" 'True/Open Families and choose Add.'

# first writer wins (script 032, review item S1): the sample is written only when the row holds none; a cleared row takes a new one from the next first message
$fw = Add-Stat @{ QuestionKeyHex = (Get-Key 'first writer'); SampleQuestion = 'First writer question'; SampleAnswer = 'First answer'; SampleTokenSet = 'first writer'; AnswerSource = 1; RoutePath = $null }
[void](Invoke-Sql "UPDATE AIAssistant.QuestionStat SET SampleSetAt = DATEADD(DAY, -10, SYSUTCDATETIME()) WHERE Id = $fw")
$fwSetAt = Invoke-Sql "SELECT CONVERT(varchar(40), SampleSetAt, 126) FROM AIAssistant.QuestionStat WHERE Id = $fw"
[void](Add-Stat @{ QuestionKeyHex = (Get-Key 'first writer'); SampleQuestion = 'Steered question'; SampleAnswer = 'Steered answer'; SampleTokenSet = 'steered'; AnswerSource = 1; RoutePath = $null })
$fwRow = Get-Stat $fw
Test-Check 'first writer wins: a later question and answer never replace the sample, the counts still go up' "$($fwRow.SampleQuestion)/$($fwRow.SampleAnswer)/$($fwRow.AskCount)/$(Invoke-Sql "SELECT SampleTokenSet FROM AIAssistant.QuestionStat WHERE Id = $fw")" 'First writer question/First answer/2/first writer'
Test-Check 'first writer wins: SampleSetAt keeps the time of the FIRST write (the 90-day window is no longer pushed forward by a later answer)' (Invoke-Sql "SELECT CONVERT(varchar(40), SampleSetAt, 126) FROM AIAssistant.QuestionStat WHERE Id = $fw") $fwSetAt
[void](Invoke-Sql "UPDATE AIAssistant.QuestionStat SET SampleQuestion = NULL, SampleAnswer = NULL, SampleTokenSet = NULL, SampleSetAt = NULL WHERE Id = $fw")
[void](Add-Stat @{ QuestionKeyHex = (Get-Key 'first writer'); SampleQuestion = 'Second life question'; SampleAnswer = 'Second life answer'; SampleTokenSet = 'second life'; AnswerSource = 1; RoutePath = $null })
Test-Check 'first writer wins: a row whose sample was cleared by the retention takes a new sample from the next write' "$((Get-Stat $fw).SampleQuestion)/$((Get-Stat $fw).SampleAnswer)/$((Get-Stat $fw).AskCount)" 'Second life question/Second life answer/3'
$fwOnlyQuestion = Add-Stat @{ QuestionKeyHex = (Get-Key 'question only row'); SampleQuestion = 'Question only'; SampleTokenSet = 'only question'; AnswerSource = 2; RoutePath = $null }
[void](Add-Stat @{ QuestionKeyHex = (Get-Key 'question only row'); SampleQuestion = 'Later question'; SampleAnswer = 'Later answer'; SampleTokenSet = 'later'; AnswerSource = 1; RoutePath = $null })
Test-Check 'first writer wins: a sample question written by a FAQ-source call holds no answer and is still not replaced by a later model answer' "$((Get-Stat $fwOnlyQuestion).SampleQuestion)/$((Get-Stat $fwOnlyQuestion).SampleAnswer -is [DBNull])" 'Question only/True'
$noPage = Add-Stat @{ QuestionKeyHex = $k1; AnswerSource = 1; RoutePath = '/not-a-published-page'; SampleQuestion = 'x' }
Test-Check 'stat record: a route that is not a Published page is stored as NULL (a made-up route cannot multiply the rows)' "$($noPage -ne $s1)/$((Get-Stat $noPage).RoutePath -is [DBNull])" 'True/True'
Test-Check 'stat record: the same question on no page is one row per page scope' ((Add-Stat @{ QuestionKeyHex = $k1; AnswerSource = 1; RoutePath = $null }) -eq $noPage) True
Test-Check 'stat record: another language is another row' ((Add-Stat @{ QuestionKeyHex = $k1; Language = 'es'; AnswerSource = 1; RoutePath = '/families' }) -ne $s1) True
Test-Check 'stat record: a FAQ hit on a new row fills the sample question only when given' "$((Get-Stat (Add-Stat @{ QuestionKeyHex = (Get-Key 'faq only'); AnswerSource = 2 })).SampleQuestion -is [DBNull])" True
Test-Check 'stat record: a key that is not valid -> -1 and nothing written' "$(Add-Stat @{ QuestionKeyHex = ('z' * 64) })/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.QuestionStat WHERE SampleQuestion IS NULL AND AskCount = 0")" '-1/0'
Test-Check 'stat: no user, account or tenant is stored (the row has only the question key, counts and samples)' (Invoke-Sql "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.QuestionStat') AND name IN (N'UserId', N'AccountId', N'TenantName', N'DioceseId', N'ParishId')") 0
Test-Check 'stat get one: no row for an unknown id' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 4; Id = 999999 })[0].Rows.Count 0

for ($i = 1; $i -le 5; $i++) { [void](Add-Stat @{ QuestionKeyHex = (Get-Key "bulk $i"); SampleQuestion = "Bulk question $i"; SampleAnswer = "Bulk answer $i"; SampleTokenSet = "bulk question$i"; AnswerSource = 1; RoutePath = $null }) }
for ($i = 1; $i -le 5; $i++) { for ($j = 1; $j -le $i; $j++) { [void](Add-Stat @{ QuestionKeyHex = (Get-Key "bulk $i"); AnswerSource = 1; RoutePath = $null }) } }
$top = Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 3 }
Test-Check 'stat list: two result sets, the most asked first by default' "$($top.Count)/$($top[0].Rows[0].AskCount -ge $top[0].Rows[1].AskCount)/$($top[0].Rows[1].AskCount -ge $top[0].Rows[2].AskCount)" '2/True/True'
Test-Check 'stat list: the total count is the whole list' ($top[1].Rows[0].TotalCount -ge 9) True
Test-Check 'stat list: no sample answer text in the list, a flag instead' "$($top[0].Columns.Contains('SampleAnswer'))/$($top[0].Columns.Contains('HasSampleAnswer'))" 'False/True'
Test-Check 'stat list: filter by page' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; RoutePath = '/families'; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount 2
Test-Check 'stat list: filter by language' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Language = 'es'; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount 1
Test-Check 'stat list: search is a prefix of the sample question' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Bulk question 3'; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount 1
Test-Check 'stat list: sort by LastAskedAt ascending is accepted' ((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; SortBy = 'LastAskedAt'; SortDescending = 0; PageNumber = 1; PageSize = 20 })[0].Rows.Count -gt 0) True
Test-Check 'stat list: ascending AskCount puts the least asked first' "$((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; SortBy = 'AskCount'; SortDescending = 0; PageNumber = 1; PageSize = 2 })[0].Rows[0].AskCount -le (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; SortBy = 'AskCount'; SortDescending = 0; PageNumber = 1; PageSize = 2 })[0].Rows[1].AskCount)" True

$bulk5 = (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Bulk question 5'; PageNumber = 1; PageSize = 5 })[0].Rows[0].Id
Test-Check 'dismiss: hides the row' "$((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 2; Id = $bulk5; IsDismissed = 1; UserId = 903 })[0].Rows[0].RowsAffected)/$((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Bulk question 5'; PageNumber = 1; PageSize = 5 })[1].Rows[0].TotalCount)" '1/0'
Test-Check 'dismiss: IncludeDismissed lists it again' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Bulk question 5'; IncludeDismissed = 1; PageNumber = 1; PageSize = 5 })[1].Rows[0].TotalCount 1
Test-Check 'dismiss: the staff user and the time are kept, the counts stay' "$((Get-Stat $bulk5).DismissedBy)/$((Get-Stat $bulk5).DismissedAt -isnot [DBNull])/$((Get-Stat $bulk5).AskCount)" '903/True/6'
Test-Check 'dismiss: already dismissed writes nothing (0)' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 2; Id = $bulk5; IsDismissed = 1; UserId = 903 })[0].Rows[0].RowsAffected 0
Test-Check 'dismiss: an unknown row -> -1' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 2; Id = 999999; IsDismissed = 1; UserId = 903 })[0].Rows[0].RowsAffected -1
Test-Check 'dismiss: restore shows it again' "$((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 2; Id = $bulk5; IsDismissed = 0; UserId = 903 })[0].Rows[0].RowsAffected)/$((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Bulk question 5'; PageNumber = 1; PageSize = 5 })[1].Rows[0].TotalCount)/$((Get-Stat $bulk5).DismissedBy -is [DBNull])" '1/1/True'
Test-Throws 'reserved: a statistic is never deleted (ActionId 3 ends in THROW)' { Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 3; Id = $bulk5 } }
Test-Throws 'unknown ActionId ends in THROW (usp_QuestionStat_Manage)' { Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 99 } }

# promote: a Draft entry from the sample, linked back
$bulk1 = (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Bulk question 1'; PageNumber = 1; PageSize = 5 })[0].Rows[0].Id
$newFaq = (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $bulk1; UserId = 904 })[0].Rows[0].Id
Test-Check 'promote: returns the new FAQ entry' ($newFaq -gt 0) True
$made = Invoke-Proc 'AIAssistant.usp_Faq_Manage' @{ ActionId = 4; Id = $newFaq }
Test-Check 'promote: a Draft in the portal and language of the question, with the sample question and answer' "$($made[0].Rows[0].Status)/$($made[0].Rows[0].PortalCode)/$($made[0].Rows[0].Language)/$($made[0].Rows[0].QuestionText)/$($made[0].Rows[0].AnswerText)/$($made[0].Rows[0].CreatedBy)" '1/seminary/en/Bulk question 1/Bulk answer 1/904'
Test-Check 'promote: stamped with the current Published version and the canonical phrase with the key and keywords' "$($made[0].Rows[0].KnowledgeVersionNumber)/$($made[1].Rows.Count)/$($made[1].Rows[0].IsCanonical)/$(Invoke-Sql "SELECT TokenSet FROM AIAssistant.FaqPhrase WHERE FaqId = $newFaq")" '2/1/True/bulk question1'
Test-Check 'promote: the statistic row is linked to the entry' (Get-Stat $bulk1).PromotedFaqId $newFaq
Test-Check 'promote: a row already promoted -> -2' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $bulk1; UserId = 904 })[0].Rows[0].Id -2
Test-Check 'promote: an unknown row -> -1' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = 999999; UserId = 904 })[0].Rows[0].Id -1
Test-Check 'promote: the NotPromoted list filter hides the promoted row' (@((Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; NotPromoted = 1; PageNumber = 1; PageSize = 100 })[0].Rows | Where-Object { $_.Id -eq $bulk1 }).Count) 0
$bare = Add-Stat @{ QuestionKeyHex = (Get-Key 'no sample at all'); AnswerSource = 2; RoutePath = $null }
Test-Check 'promote: a row that holds no sample question -> -3' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $bare; UserId = 904 })[0].Rows[0].Id -3
$dupStat = Add-Stat @{ QuestionKeyHex = (Get-Key 'where is the report'); SampleQuestion = 'Where is the report'; SampleAnswer = 'x'; SampleTokenSet = 'report where'; AnswerSource = 1; RoutePath = $null }
Test-Check 'promote: a FAQ entry for this question exists already in the scope -> -4' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $dupStat; UserId = 904 })[0].Rows[0].Id -4
$phraseStat = Add-Stat @{ QuestionKeyHex = (Get-Key 'register a family'); SampleQuestion = 'Register a family'; SampleAnswer = 'x'; SampleTokenSet = 'family register'; AnswerSource = 1; RoutePath = $null }
[void](Edit-Faq $f1 @{ QuestionText = $q1; RoutePath = $null; PhrasesJson = (New-Phrases $q1 @('Add family', 'Register a family')) })
Test-Check 'promote: the question is already a phrase of another entry of the scope -> -5' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $phraseStat; UserId = 904 })[0].Rows[0].Id -5
$noAnswer = Add-Stat @{ QuestionKeyHex = (Get-Key 'only a question'); SampleQuestion = 'Only a question'; SampleAnswer = $null; SampleTokenSet = 'only question'; AnswerSource = 2; RoutePath = $null }
$emptyFaq = (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $noAnswer; UserId = 904 })[0].Rows[0].Id
Test-Check 'promote: a sample question with no sample answer makes a Draft with an empty answer' "$($emptyFaq -gt 0)/$(Invoke-Sql "SELECT LEN(AnswerText) FROM AIAssistant.FaqEntry WHERE Id = $emptyFaq")" 'True/0'
Test-Check 'status: an entry with no answer cannot be activated (-2)' (Set-FaqStatus $emptyFaq 2) -2

# ---- 7. the retention of the samples (usp_Retention_Manage 4, script 033) ---------------------------------------------------------------------------------
[void](Invoke-Sql "UPDATE AIAssistant.QuestionStat SET SampleSetAt = DATEADD(DAY, -200, SYSUTCDATETIME()) WHERE Id IN ($bulk1, $bulk5)")
[void](Invoke-Sql "UPDATE AIAssistant.QuestionStat SET SampleSetAt = DATEADD(DAY, -5, SYSUTCDATETIME()) WHERE Id = $s1")
$before = Get-Stat $bulk1
$ret = Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 4; BatchSize = 100; MaxBatches = 10 }
Test-Check 'retention 4: reports the cleared rows and the retention days (90 by default)' "$($ret[0].Rows[0].SamplesCleared -ge 2)/$($ret[0].Rows[0].RetentionDays)" 'True/90'
$cleared = Get-Stat $bulk1
Test-Check 'retention 4: the sample question, the sample answer and the keywords are cleared' "$($cleared.SampleQuestion -is [DBNull])/$($cleared.SampleAnswer -is [DBNull])/$(Invoke-Sql "SELECT CASE WHEN SampleTokenSet IS NULL AND SampleSetAt IS NULL THEN 1 ELSE 0 END FROM AIAssistant.QuestionStat WHERE Id = $bulk1")" 'True/True/1'
Test-Check 'retention 4: the counts, the key and the promoted link STAY' "$($cleared.AskCount)/$($cleared.ModelAnswerCount)/$($cleared.PromotedFaqId)/$($cleared.FirstAskedAt -eq $before.FirstAskedAt)" "$($before.AskCount)/$($before.ModelAnswerCount)/$newFaq/True"
Test-Check 'retention 4: a recent sample is kept' "$((Get-Stat $s1).SampleQuestion)" 'How do I add a family?'
Test-Check 'retention 4: the promoted FAQ entry keeps its own text (the entry is staff text, not a sample)' (Invoke-Sql "SELECT AnswerText FROM AIAssistant.FaqEntry WHERE Id = $newFaq") 'Bulk answer 1'
Test-Check 'retention 4: a cleared row can no longer be promoted (-3) and still counts' (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $bulk5; UserId = 904 })[0].Rows[0].Id -3
Test-Check 'retention 4: a second run finds nothing more to clear' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 4; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].SamplesCleared 0
Test-Check 'retention 1 and 2 still answer (script 025 behaviour kept)' "$((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Columns.Contains('MessagesDeleted'))/$((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 2 })[0].Columns.Contains('AuditRowsDeleted'))" 'True/True'

# ---- 7b. retention 5 (script 037, review item S3): the chat-derived text of the Draft FAQ entries made by a promote and never edited ----------------------------------
function New-PromotedDraft([string]$Text, [string]$Answer) {
    $sid = Add-Stat @{ QuestionKeyHex = (Get-Key $Text.ToLowerInvariant()); SampleQuestion = $Text; SampleAnswer = $Answer; SampleTokenSet = ($Text.ToLowerInvariant() -replace '[^a-z0-9 ]', ''); AnswerSource = 1; RoutePath = $null }
    return (Invoke-Proc 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 6; Id = $sid; UserId = 905 })[0].Rows[0].Id
}
$pOld = $newFaq                                                   # promoted in section 6, never edited, a Draft
$pEdited = New-PromotedDraft 'Retention edited question' 'Chat derived answer two'
[void](Edit-Faq $pEdited @{ QuestionText = 'Retention edited question'; AnswerText = 'Staff reviewed answer.' })
$pActivated = New-PromotedDraft 'Retention activated question' 'Chat derived answer three'
[void](Set-FaqStatus $pActivated 2)
[void](Set-FaqStatus $pActivated 1)                              # back to Draft: the status change stamped UpdatedAt, so staff touched it
$pRecent = New-PromotedDraft 'Retention recent question' 'Chat derived answer four'
$pStaff = Add-Faq @{ QuestionText = 'Retention staff written question'; AnswerText = 'Written by staff.' }
[void](Invoke-Sql "UPDATE AIAssistant.FaqEntry SET CreatedAt = DATEADD(DAY, -200, SYSUTCDATETIME()) WHERE Id IN ($pOld, $pEdited, $pActivated, $pStaff)")
Test-Check 'retention 5 setup: the unedited promoted Draft has no UpdatedAt, the edited and the re-drafted ones have' "$(Invoke-Sql "SELECT CASE WHEN UpdatedAt IS NULL THEN 'null' ELSE 'set' END FROM AIAssistant.FaqEntry WHERE Id = $pOld")/$(Invoke-Sql "SELECT CASE WHEN UpdatedAt IS NULL THEN 'null' ELSE 'set' END FROM AIAssistant.FaqEntry WHERE Id = $pEdited")/$(Invoke-Sql "SELECT CASE WHEN UpdatedAt IS NULL THEN 'null' ELSE 'set' END FROM AIAssistant.FaqEntry WHERE Id = $pActivated")" 'null/set/set'
$beforeShell = Invoke-Sql "SELECT CONCAT(PortalCode, '/', Language, '/', QuestionText, '/', Status) FROM AIAssistant.FaqEntry WHERE Id = $pOld"
$r5 = Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 5; BatchSize = 100; MaxBatches = 10 }
Test-Check 'retention 5: reports the cleared entries and the retention days (90 by default)' "$($r5[0].Rows[0].DraftsCleared)/$($r5[0].Rows[0].RetentionDays)" '1/90'
Test-Check 'retention 5: the answer of the unedited promoted Draft is empty and its phrases are gone' "$(Invoke-Sql "SELECT LEN(AnswerText) FROM AIAssistant.FaqEntry WHERE Id = $pOld")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqPhrase WHERE FaqId = $pOld")" '0/0'
Test-Check 'retention 5: the entry SHELL stays (portal, language, question text, Draft status) and the statistic still points at it' "$(Invoke-Sql "SELECT CONCAT(PortalCode, '/', Language, '/', QuestionText, '/', Status) FROM AIAssistant.FaqEntry WHERE Id = $pOld")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.QuestionStat WHERE PromotedFaqId = $pOld")" "$beforeShell/1"
Test-Check 'retention 5: an entry staff EDITED keeps its answer and phrases' "$(Invoke-Sql "SELECT AnswerText FROM AIAssistant.FaqEntry WHERE Id = $pEdited")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqPhrase WHERE FaqId = $pEdited")" 'Staff reviewed answer./1'
Test-Check 'retention 5: an entry that was activated and put back to Draft (a status change stamps UpdatedAt) keeps its answer' (Invoke-Sql "SELECT AnswerText FROM AIAssistant.FaqEntry WHERE Id = $pActivated") 'Chat derived answer three'
Test-Check 'retention 5: a promoted Draft younger than the retention days keeps its answer' (Invoke-Sql "SELECT AnswerText FROM AIAssistant.FaqEntry WHERE Id = $pRecent") 'Chat derived answer four'
Test-Check 'retention 5: a Draft staff wrote themselves (not promoted) keeps its answer however old it is' (Invoke-Sql "SELECT AnswerText FROM AIAssistant.FaqEntry WHERE Id = $pStaff") 'Written by staff.'
Test-Check 'retention 5: a Draft with no answer cannot be activated (the status change answers -2) and stays a Draft' "$(Set-FaqStatus $pOld 2)/$(Invoke-Sql "SELECT Status FROM AIAssistant.FaqEntry WHERE Id = $pOld")" '-2/1'
Test-Check 'retention 5: a second run finds nothing more to clear' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 5; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].DraftsCleared 0
Test-Check 'retention 5: staff can write the answer again; the update rebuilds the phrases and activation then works' "$(Edit-Faq $pOld @{ QuestionText = 'Bulk question 1'; AnswerText = 'Rewritten by staff.' })/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqPhrase WHERE FaqId = $pOld")/$(Set-FaqStatus $pOld 2)" '1/1/1'
# batches: 250 old unedited promoted Drafts are cleared 100 per batch, at most 2 batches a run
[void](Invoke-Sql @"
;WITH n AS (SELECT TOP (250) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, CreatedAt)
SELECT 'seminary', NULL, 'en', CONCAT(N'Batch promoted ', i), HASHBYTES('SHA2_256', CONCAT('batch promoted ', i)), N'chat derived answer', 1, DATEADD(DAY, -200, SYSUTCDATETIME()) FROM n;
INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet) SELECT Id, QuestionText, QuestionKey, N'batch promoted' FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'Batch promoted %';
INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, AskCount, PromotedFaqId) SELECT 'seminary', NULL, 'en', HASHBYTES('SHA2_256', CONCAT('batch stat ', Id)), 2, Id FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'Batch promoted %';
"@)
Test-Check 'retention 5 batches: two batches of 100 clear 200 of the 250' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 5; BatchSize = 100; MaxBatches = 2 })[0].Rows[0].DraftsCleared 200
Test-Check 'retention 5 batches: the next run clears the other 50, the one after clears none' "$((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 5; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].DraftsCleared)/$((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 5; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].DraftsCleared)" '50/0'
Test-Check 'retention 5 batches: no answer and no phrase of those 250 entries is left' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'Batch promoted %' AND LEN(AnswerText) > 0")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqPhrase AS p INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId WHERE e.QuestionText LIKE N'Batch promoted %'")" '0/0'

# ---- 7c. retention 6 (script 037, review item S7): the single-ask statistics that hold no sample --------------------------------------------------------------------
[void](Invoke-Sql "DELETE FROM AIAssistant.QuestionStat WHERE PromotedFaqId IS NULL AND AskCount = 1 AND SampleSetAt IS NULL")
function Add-RawStat([string]$Name, [int]$Asks, [int]$Days, [string]$Sample, [int]$Dismissed, $Promoted) {
    $sampleSql = if ($Sample) { "N'$Sample'" } else { 'NULL' }
    $setAtSql = if ($Sample) { "SYSUTCDATETIME()" } else { 'NULL' }
    $promotedSql = if ($null -ne $Promoted) { "$Promoted" } else { 'NULL' }
    return [long](Invoke-Sql "INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleSetAt, AskCount, ModelAnswerCount, LastAskedAt, IsDismissed, PromotedFaqId) VALUES ('seminary', NULL, 'en', HASHBYTES('SHA2_256', 'raw $Name'), $sampleSql, $setAtSql, $Asks, $Asks, DATEADD(DAY, -$Days, SYSUTCDATETIME()), $Dismissed, $promotedSql); SELECT CAST(SCOPE_IDENTITY() AS bigint)")
}
$gone = Add-RawStat 'old singleton' 1 400 $null 0 $null
$keepTwice = Add-RawStat 'old asked twice' 2 400 $null 0 $null
$keepSample = Add-RawStat 'old with sample' 1 400 'Held sample' 0 $null
$keepPromoted = Add-RawStat 'old promoted' 1 400 $null 0 $pStaff
$keepDismissed = Add-RawStat 'old dismissed' 1 400 $null 1 $null
$keepRecent = Add-RawStat 'recent singleton' 1 30 $null 0 $null
$r6 = Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6; BatchSize = 100; MaxBatches = 10 }
Test-Check 'retention 6: reports the deleted rows and the period (365 days by default)' "$($r6[0].Rows[0].RowsDeleted)/$($r6[0].Rows[0].RetentionDays)" '1/365'
Test-Check 'retention 6: the old single-ask row without a sample is deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.QuestionStat WHERE Id = $gone") 0
Test-Check 'retention 6: kept: asked twice, holds a sample, promoted, dismissed, and a single-ask row younger than the period' ((@($keepTwice, $keepSample, $keepPromoted, $keepDismissed, $keepRecent) | ForEach-Object { Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.QuestionStat WHERE Id = $_" }) -join ',') '1,1,1,1,1'
[void](Invoke-Sql "INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, AskCount, LastAskedAt) SELECT TOP (250) 'seminary', NULL, 'en', HASHBYTES('SHA2_256', CONCAT('raw bulk ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)))), 1, DATEADD(DAY, -500, SYSUTCDATETIME()) FROM sys.all_objects")
Test-Check 'retention 6 batches: two batches of 100 delete 200 of the 250' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6; BatchSize = 100; MaxBatches = 2 })[0].Rows[0].RowsDeleted 200
Test-Check 'retention 6 batches: the next run deletes the other 50, the one after none' "$((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].RowsDeleted)/$((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].RowsDeleted)" '50/0'
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'5' WHERE SettingKey = N'QuestionStatSingletonPurgeDays'")
$clampLow = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6 })[0].Rows[0].RetentionDays
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'99999' WHERE SettingKey = N'QuestionStatSingletonPurgeDays'")
$clampHigh = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6 })[0].Rows[0].RetentionDays
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'not a number' WHERE SettingKey = N'QuestionStatSingletonPurgeDays'")
$clampBad = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6 })[0].Rows[0].RetentionDays
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'365' WHERE SettingKey = N'QuestionStatSingletonPurgeDays'")
Test-Check 'retention 6: the period is clamped to 30 to 3650 and a value that is not a number gives the default 365' "$clampLow/$clampHigh/$clampBad" '30/3650/365'
Test-Check 'retention 6: the setting row exists with the default 365' (Invoke-Sql "SELECT SettingValue FROM AIAssistant.Setting WHERE SettingKey = N'QuestionStatSingletonPurgeDays'") '365'
Test-Throws 'retention: ActionId 7 is unknown (the actions are 1 to 6)' { Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 7 } }

Test-Throws 'retention 3 stays reserved (usage and ledger rows are never purged)' { Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 3 } }
Test-Throws 'retention: an unknown ActionId ends in THROW' { Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 99 } }

# ---- 8. plan and timing at volume: 100,000 question rows and 5,000 phrases, in a transaction that is ROLLED BACK ------------------------------------------
$existingStats = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.QuestionStat")
$existingFaq = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqEntry")
$transaction = $connection.BeginTransaction()
try {
    $seed = $connection.CreateCommand(); $seed.Transaction = $transaction; $seed.CommandTimeout = 600
    $seed.CommandText = @"
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleAnswer, SampleTokenSet, SampleSetAt, AskCount, ModelAnswerCount, FaqHitCount)
SELECT CASE WHEN i % 2 = 0 THEN 'diocese' ELSE 'parish' END, NULL, CASE WHEN i % 5 = 0 THEN 'es' ELSE 'en' END, HASHBYTES('SHA2_256', CONCAT('perf question ', i)),
       CONCAT(N'Perf question number ', i), REPLICATE(N'Answer text. ', 20), CONCAT(N'number perf question', i), SYSUTCDATETIME(), 1 + (i * 7919) % 1000, 1 + (i * 7919) % 1000, 0
FROM n;
;WITH n AS (SELECT TOP (2500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, HitCount)
SELECT 'diocese', CASE WHEN i % 4 = 0 THEN CONCAT(N'/page', i % 50) END, 'en', CONCAT(N'Perf faq ', i), HASHBYTES('SHA2_256', CONCAT('perf faq ', i)), N'A perf answer.', 2, i % 100 FROM n;
INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet)
SELECT e.Id, e.QuestionText, e.QuestionKey, CONCAT(N'faq perf', e.Id) FROM AIAssistant.FaqEntry AS e WHERE e.QuestionText LIKE N'Perf faq %'
UNION ALL SELECT e.Id, CONCAT(e.QuestionText, N' again'), HASHBYTES('SHA2_256', CONCAT(e.QuestionText, N' again')), CONCAT(N'again faq perf', e.Id) FROM AIAssistant.FaqEntry AS e WHERE e.QuestionText LIKE N'Perf faq %';
UPDATE STATISTICS AIAssistant.QuestionStat; UPDATE STATISTICS AIAssistant.FaqEntry; UPDATE STATISTICS AIAssistant.FaqPhrase;
"@
    [void]$seed.ExecuteNonQuery()
    $count = $connection.CreateCommand(); $count.Transaction = $transaction
    $count.CommandText = "SELECT CONCAT((SELECT COUNT(1) FROM AIAssistant.QuestionStat), '/', (SELECT COUNT(1) FROM AIAssistant.FaqPhrase WHERE PhraseText LIKE N'Perf faq%'))"
    $seen = $count.ExecuteScalar()
    Write-Host "      seeded (statistic rows incl. earlier test rows / perf phrases): $seen"

    # the commands of this section must run inside the transaction
    function Invoke-ProcT([string]$Name, [hashtable]$Params) {
        $command = $connection.CreateCommand(); $command.Transaction = $transaction; $command.CommandType = [System.Data.CommandType]::StoredProcedure; $command.CommandText = $Name; $command.CommandTimeout = 300
        foreach ($key in $Params.Keys) { $value = $Params[$key]; if ($null -eq $value) { $value = [DBNull]::Value }; [void]$command.Parameters.AddWithValue('@' + $key, $value) }
        $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command; $set = New-Object System.Data.DataSet; [void]$adapter.Fill($set); return , $set.Tables
    }
    function Measure-CallT([string]$Label, [string]$Name, [hashtable]$Params, [int]$MaxMs, [int]$MaxReads) {
        $io = $connection.CreateCommand(); $io.Transaction = $transaction; $io.CommandText = 'SET STATISTICS IO ON'; [void]$io.ExecuteNonQuery()
        $script:messages.Clear()
        $watch = [System.Diagnostics.Stopwatch]::StartNew(); [void](Invoke-ProcT $Name $Params); $watch.Stop()
        $io.CommandText = 'SET STATISTICS IO OFF'; [void]$io.ExecuteNonQuery()
        $reads = 0; foreach ($m in $script:messages) { foreach ($h in [regex]::Matches($m, 'logical reads (\d+)')) { $reads += [int]$h.Groups[1].Value } }
        Write-Host ("      {0}: {1} ms, {2} logical reads" -f $Label, $watch.ElapsedMilliseconds, $reads)
        Test-Check "$Label (under $MaxMs ms and $MaxReads logical reads)" ($watch.ElapsedMilliseconds -lt $MaxMs -and $reads -lt $MaxReads) True
    }
    $perfKey = (Get-Key 'perf faq 1234')
    [void](Invoke-ProcT 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 1; PortalCode = 'diocese'; RoutePath = $null; Language = 'en'; PhraseKeyHex = $perfKey })
    Measure-CallT 'perf: exact lookup (an index seek on the phrase key) at 5,000 phrases' 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 1; PortalCode = 'diocese'; RoutePath = '/page4'; Language = 'en'; PhraseKeyHex = $perfKey } 200 20
    Measure-CallT 'perf: exact lookup, a miss' 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 1; PortalCode = 'diocese'; RoutePath = '/page4'; Language = 'en'; PhraseKeyHex = (Get-Key 'perf nothing here') } 200 20
    Measure-CallT 'perf: candidates (200) at 5,000 phrases and 2,500 entries' 'AIAssistant.usp_Faq_Lookup' @{ ActionId = 2; PortalCode = 'diocese'; RoutePath = '/page4'; Language = 'en'; MaxCandidates = 200 } 200 1000
    Measure-CallT 'perf: FAQ list, first page' 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PortalCode = 'diocese'; PageNumber = 1; PageSize = 20 } 300 1000
    Measure-CallT 'perf: FAQ list, search by prefix' 'AIAssistant.usp_Faq_Manage' @{ ActionId = 5; PortalCode = 'diocese'; Search = 'Perf faq 12'; PageNumber = 1; PageSize = 20 } 300 1000
    Measure-CallT 'perf: top questions, first page (default order, IX_QuestionStat_Top) at 100,000 rows' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 20 } 200 2500
    Measure-CallT 'perf: top questions, filtered by portal and language' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; PortalCode = 'parish'; Language = 'en'; PageNumber = 1; PageSize = 20 } 200 2500
    Measure-CallT 'perf: top questions, search by prefix of the sample question (IX_QuestionStat_SampleQuestion) at 100,000 rows' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; Search = 'Perf question number 12'; PageNumber = 1; PageSize = 20 } 200 2500
    Measure-CallT 'perf: top questions, sorted by FaqHitCount (no index, accepted: reads the table and sorts)' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; SortBy = 'FaqHitCount'; SortDescending = 1; PageNumber = 1; PageSize = 20 } 2000 30000
    Measure-CallT 'perf: top questions, sorted by ModelAnswerCount (no index, accepted: reads the table and sorts)' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; SortBy = 'ModelAnswerCount'; SortDescending = 1; PageNumber = 1; PageSize = 20 } 2000 30000
    Measure-CallT 'perf: top questions, a deep page 500' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; PageNumber = 500; PageSize = 20 } 300 3000
    Measure-CallT 'perf: top questions, sorted by LastAskedAt (IX_QuestionStat_LastAsked)' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; SortBy = 'LastAskedAt'; SortDescending = 1; PageNumber = 1; PageSize = 20 } 300 3000
    Measure-CallT 'perf: record an asked question (a seek on UX_QuestionStat_Scope_Key) at 100,000 rows' 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 1; PortalCode = 'diocese'; RoutePath = $null; Language = 'en'; QuestionKeyHex = (Get-Key 'perf question 5000'); SampleQuestion = $null; SampleAnswer = $null; SampleTokenSet = $null; AnswerSource = 2 } 200 50
    $rows = (Invoke-ProcT 'AIAssistant.usp_QuestionStat_Manage' @{ ActionId = 5; PortalCode = 'parish'; PageNumber = 1; PageSize = 5 })
    Test-Check 'perf: the top list is ordered by AskCount descending at volume' ($rows[0].Rows[0].AskCount -ge $rows[0].Rows[1].AskCount) True
    $clear = $connection.CreateCommand(); $clear.Transaction = $transaction; $clear.CommandTimeout = 600
    $clear.CommandText = "UPDATE AIAssistant.QuestionStat SET SampleSetAt = DATEADD(DAY, -400, SYSUTCDATETIME())"
    [void]$clear.ExecuteNonQuery()
    Measure-CallT 'perf: retention clears the samples of 100,000 rows in batches (4 batches of 25,000)' 'AIAssistant.usp_Retention_Manage' @{ ActionId = 4; BatchSize = 10000; MaxBatches = 20 } 20000 5000000
    $single = $connection.CreateCommand(); $single.Transaction = $transaction; $single.CommandTimeout = 600
    $single.CommandText = "UPDATE AIAssistant.QuestionStat SET AskCount = 1, ModelAnswerCount = 1, LastAskedAt = DATEADD(DAY, -400, SYSUTCDATETIME()) WHERE QuestionKey IN (SELECT QuestionKey FROM AIAssistant.QuestionStat WHERE SampleQuestion IS NULL)"
    [void]$single.ExecuteNonQuery()
    Measure-CallT 'perf: retention deletes the old single-ask rows of 100,000 (IX_QuestionStat_Singleton, 10 batches of 10,000)' 'AIAssistant.usp_Retention_Manage' @{ ActionId = 6; BatchSize = 10000; MaxBatches = 20 } 20000 5000000

}
finally {
    $transaction.Rollback()
}
Test-Check 'perf: the seed was rolled back (no perf row is left)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.QuestionStat")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.FaqEntry")" "$existingStats/$existingFaq"

# ---- clean up the rows this harness made -----------------------------------------------------------------------------------------------------------------
[void](Invoke-Sql "DELETE FROM AIAssistant.AssistantRequest WHERE Source = 2")
[void](Invoke-Sql "DELETE FROM AIAssistant.QuestionStat")
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqPhrase")
[void](Invoke-Sql "DELETE FROM AIAssistant.FaqEntry")
[void](Invoke-Sql "DELETE FROM AIAssistant.KnowledgePage WHERE VersionId IN (SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'seminary')")
[void](Invoke-Sql "DELETE FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'seminary'")
[void](Invoke-Sql "DELETE FROM AIAssistant.ConversationMessage WHERE ConversationId = $conv")
[void](Invoke-Sql "DELETE FROM AIAssistant.Conversation WHERE Id = $conv")

Write-Host ""
Write-Host "$($script:checks - $script:failures) of $($script:checks) checks passed, $($script:failures) failed."
$connection.Close()
if ($script:failures -gt 0) { exit 1 }
