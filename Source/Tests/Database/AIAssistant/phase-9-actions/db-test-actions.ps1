# AI actions (scripts 024 and 020, earlier scripts 078 and 079): behaviour checks of the pending-action store and the write-rights proc against a SCRATCH database (default aiactions_scratch).
# What it proves: a proposal is created only in a conversation of its user and account; one waiting change per conversation; the owner predicate on every action (another user, account or portal gets no row); approve is ONE
# conditional update (at most once: the second claim and a replay change nothing); an expired row can never be claimed; complete only moves an Executing row; reject only a Pending one; the list is the conversation's own;
# the write right is the Read/Write right only (Read Only is not enough, a locked user or another parish gets nothing); the retention job removes old proposals with the chat text and keeps recent ones; both scripts apply twice.
# Prepare:  an empty database whose name ends in _scratch holding the fixture tables of phase-8 (db-fixture-portal-tables.sql) and the AIAssistant scripts 001 to 024 (the menu script 025 may fail there: it is not needed);
#           the harness applies 001 to 007, 009, 010, 020, 021 and 024 TWICE itself (-SkipApply to leave that out).
# Run:      powershell -NoProfile -File db-test-actions.ps1 [-Server .\SQLEXPRESS] [-Database aiactions_scratch] [-SkipApply]
# SAFETY:   it refuses any database whose name does not end in "_scratch"; it empties the rows it seeds and leaves its seed in place (run it again: the result is the same).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiactions_scratch', [switch]$SkipApply)
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$scriptFolder = Join-Path $here '..\..\..\..\Database\AIAssistant'

if (-not $SkipApply) {
    $files = @('001_AIAssistant_Schema.sql', '002_AIAssistant_ProviderModel.sql', '003_AIAssistant_Tenant.sql', '004_AIAssistant_Credential.sql', '005_AIAssistant_Token.sql', '006_AIAssistant_Chat.sql', '007_AIAssistant_Knowledge.sql', '009_AIAssistant_Faq.sql', '010_AIAssistant_Functions.sql', '020_AIAssistant_Admin_Support.sql', '021_AIAssistant_DataTool_Core.sql', '024_AIAssistant_PendingAction_Manage.sql') | ForEach-Object { Join-Path $scriptFolder $_ }
    foreach ($pass in 1, 2) { foreach ($file in $files) { & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $file; if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed for $file (pass $pass)" } } }
    Write-Host 'applied scripts 001 to 007, 009, 010, 020, 021 and 024 twice without an error'
}

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0

function Invoke-Sql([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 120; return $c.ExecuteScalar() }
function Invoke-Batch([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 120; [void]$c.ExecuteNonQuery() }

# one call of a procedure: returns the rows of the first result set
function Invoke-Proc([string]$Procedure, [hashtable]$Params) {
    $c = $connection.CreateCommand()
    $c.CommandType = [System.Data.CommandType]::StoredProcedure
    $c.CommandText = "AIAssistant.$Procedure"
    foreach ($key in $Params.Keys) {
        $value = $Params[$key]
        $p = New-Object System.Data.SqlClient.SqlParameter
        $p.ParameterName = "@$key"
        if ($key -eq 'PayloadHash') { $p.SqlDbType = [System.Data.SqlDbType]::Binary; $p.Size = 32 }
        if ($null -eq $value) { $p.Value = [DBNull]::Value } else { $p.Value = $value }
        [void]$c.Parameters.Add($p)
    }
    $set = New-Object System.Data.DataSet
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $c
    [void]$adapter.Fill($set)
    if ($set.Tables.Count -eq 0) { return ,@() }
    return ,@($set.Tables[0].Rows)
}
function Merge-Args([hashtable]$Base, [hashtable]$Over) { $m = @{} + $Base; foreach ($k in $Over.Keys) { $m[$k] = $Over[$k] }; return $m }
function Invoke-Action([int]$ActionId, [hashtable]$Params) { $all = @{ ActionId = $ActionId } + $Params; return Invoke-Proc 'usp_PendingAction_Manage' $all }

function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-Throws([string]$Name, [scriptblock]$Action, [string]$Fragment) {
    $script:checks++
    try { & $Action | Out-Null; $script:failures++; Write-Host "FAIL  $Name  expected an error, none was raised" -ForegroundColor Red }
    catch { $detail = "$($_.Exception.InnerException.Number) $($_.Exception)"; if ($detail -like "*$Fragment*") { Write-Host "ok    $Name" } else { $script:failures++; Write-Host "FAIL  $Name  expected [$Fragment] got [$($_.Exception.Message)]" -ForegroundColor Red } }
}
$hash = [byte[]](1..32)

# ---- seed ----------------------------------------------------------------------------------------------------------------------------------------------------
Invoke-Batch @"
DELETE FROM AIAssistant.PendingAction;
DELETE FROM AIAssistant.ConversationMessage;
DELETE FROM AIAssistant.AssistantRequest;
DELETE FROM AIAssistant.Conversation;
DELETE FROM AIAssistant.TenantAiAccount WHERE DioceseId IN (901, 902);
DELETE FROM dbo.UserRole WHERE UserId IN (9101, 9102, 9103, 9104, 9201, 9202, 9203);
DELETE FROM dbo.UserDetails WHERE Id IN (9101, 9102, 9103, 9104, 9201, 9202, 9203);
DELETE FROM Diocese.ModuleRight WHERE DioceseId IN (901, 902);
DELETE FROM Parish.ModuleRight WHERE FeatureId IN (7, 21);
DELETE FROM Parish.ModuleFeature WHERE Id IN (7, 21);
DELETE FROM dbo.Parish WHERE Id IN (9301, 9302);
DELETE FROM dbo.Diocese WHERE Id IN (901, 902);
SET IDENTITY_INSERT dbo.Diocese ON;
INSERT INTO dbo.Diocese (Id, Name, TimeZoneId) VALUES (901, N'Diocese A', NULL), (902, N'Diocese B', NULL);
SET IDENTITY_INSERT dbo.Diocese OFF;
SET IDENTITY_INSERT dbo.Parish ON;
INSERT INTO dbo.Parish (Id, DioceseId, MainParishId, Code, Name, PastorId, AdminUserId, City, StateId, Mobile) VALUES (9301, 901, NULL, N'PA', N'Parish A', NULL, 9201, N'Town', 1, N'555-0100'), (9302, 901, NULL, N'PB', N'Parish B', NULL, 9202, N'Town', 1, N'555-0101');
SET IDENTITY_INSERT dbo.Parish OFF;
SET IDENTITY_INSERT dbo.UserDetails ON;
INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (9101, 901, NULL, N'a@x', N'Ann', N'Admin', 1, 1, 0, 0, 1, 0), (9102, 901, NULL, N'b@x', N'Sue', N'Secretary', 2, 1, 0, 0, 1, 0), (9103, 902, NULL, N'c@x', N'Other', N'Admin', 1, 1, 0, 0, 1, 0), (9104, 901, NULL, N'd@x', N'Locked', N'Admin', 1, 1, 1, 0, 1, 0),
 (9201, 901, 9301, N'e@x', N'Pat', N'Parish', 1, 1, 0, 0, 0, 1), (9202, 901, 9302, N'f@x', N'Pia', N'Parish', 1, 1, 0, 0, 0, 1), (9203, 901, 9301, N'g@x', N'Mia', N'Member', 10, 1, 0, 0, 0, 1);
SET IDENTITY_INSERT dbo.UserDetails OFF;
-- Diocese: role 1 writes announcements (5) and vicariates (9) and only READS parishes (10); role 2 only reads announcements
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (901, 1, 5, 1), (901, 1, 9, 1), (901, 1, 10, 2), (901, 2, 5, 2);
-- Parish: role 1 writes everything by the default row, role 10 reads announcements
INSERT INTO Parish.ModuleFeature (Id, Title, IsActive) VALUES (7, N'Staff', 1), (21, N'Announcements', 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (NULL, 1, 7, 1), (NULL, 1, 21, 1), (NULL, 10, 21, 2);
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled, ApplyToChildParishes, DefaultLanguage, KeyMode, FallbackToPlatform, AllowAllUsers) VALUES (1, 901, NULL, 1, 0, N'en', 1, 0, 1), (1, 902, NULL, 1, 0, N'en', 1, 0, 1);
"@
$accountA = [int](Invoke-Sql 'SELECT Id FROM AIAssistant.TenantAiAccount WHERE DioceseId = 901')
$accountB = [int](Invoke-Sql 'SELECT Id FROM AIAssistant.TenantAiAccount WHERE DioceseId = 902')
Invoke-Batch "INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language) VALUES ($accountA, 9101, N'en'), ($accountA, 9101, N'en'), ($accountB, 9103, N'en'), ($accountA, 9102, N'en')"
$conversationsOfAnn = @(Invoke-Sql "SELECT STRING_AGG(CAST(Id AS varchar(20)), ',') WITHIN GROUP (ORDER BY Id) FROM AIAssistant.Conversation WHERE UserId = 9101") -split ','
$c1 = [long]$conversationsOfAnn[0]; $c2 = [long]$conversationsOfAnn[1]
$c3 = [long](Invoke-Sql 'SELECT Id FROM AIAssistant.Conversation WHERE UserId = 9103')   # the conversation of a user of the OTHER account
$payload = '{"fields":{"title":"Welcome","content":"Hello <b>all</b>","dateFrom":"2026-12-10","postTo":"All"}}'

# ---- write rights ----------------------------------------------------------------------------------------------------------------------------------------------
function Get-Rights([string]$Portal, [int]$Diocese, [int]$Parish, [int]$User, [int]$Role, [string]$Features) {
    $rows = Invoke-Proc 'usp_Action_Rights' @{ PortalCode = $Portal; DioceseId = $Diocese; ParishId = $(if ($Parish -gt 0) { $Parish } else { $null }); UserId = $User; RoleId = $Role; FeatureIds = $Features }
    return (@($rows | ForEach-Object { $_['FeatureId'] }) -join ',')
}
Test-Check 'rights: diocese admin writes announcements and vicariates, a Read Only feature is not offered' (Get-Rights 'diocese' 901 0 9101 1 '5,9,10') '5,9'
Test-Check 'rights: Read Only role gets nothing' (Get-Rights 'diocese' 901 0 9102 2 '5,9,10') ''
Test-Check 'rights: a locked user gets nothing' (Get-Rights 'diocese' 901 0 9104 1 '5,9') ''
Test-Check 'rights: another diocese gets nothing' (Get-Rights 'diocese' 902 0 9101 1 '5,9') ''
Test-Check 'rights: parish admin writes by the default row' (Get-Rights 'parish' 901 9301 9201 1 '7,21') '7,21'
Test-Check 'rights: parish member with Read Only gets nothing' (Get-Rights 'parish' 901 9301 9203 10 '7,21') ''
Test-Check 'rights: a user of another parish gets nothing' (Get-Rights 'parish' 901 9301 9202 1 '7,21') ''
Test-Check 'rights: junk ids are ignored' (Get-Rights 'diocese' 901 0 9101 1 'x,,5, 5 ,9') '5,9'
Test-Check 'rights: an unknown portal gets nothing' (Get-Rights 'event' 901 0 9101 1 '5,9') ''

# ---- create ----------------------------------------------------------------------------------------------------------------------------------------------------
$create = @{ AccountId = $accountA; UserId = 9101; ConversationId = $c1; MessageId = $null; PortalCode = 'diocese'; ActionCode = 'CreateAnnouncement'; Title = 'New announcement: Welcome'; PayloadJson = $payload; PayloadHash = $hash; Minutes = 15 }
$first = (Invoke-Action 1 $create)[0]
Test-Check 'create: one row, Pending, Changed' "$($first['Status'])/$($first['Changed'])" '1/True'
Test-Check 'create: the payload and the hash are stored as given' "$($first['PayloadJson'] -ceq $payload)/$(([byte[]]$first['PayloadHash'] -join ',') -eq ($hash -join ','))" 'True/True'
$minutes = [int](Invoke-Sql "SELECT DATEDIFF(MINUTE, CreatedAt, ExpiresAt) FROM AIAssistant.PendingAction WHERE Id = $($first['Id'])")
Test-Check 'create: expires after the minutes given' $minutes 15
$limited = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 500 }))[0]
Test-Check 'create: minutes are clamped to 120' ([int](Invoke-Sql "SELECT DATEDIFF(MINUTE, CreatedAt, ExpiresAt) FROM AIAssistant.PendingAction WHERE Id = $($limited['Id'])")) 120
Test-Check 'create: a second proposal of the conversation expires the first' ([int](Invoke-Sql "SELECT Status FROM AIAssistant.PendingAction WHERE Id = $($first['Id'])")) 6
Test-Check 'create: in the conversation of another user nothing is written' (Invoke-Action 1 (Merge-Args $create @{ ConversationId = $c3 })).Count 0
Test-Check 'create: another user in the same account nothing is written' (Invoke-Action 1 (Merge-Args $create @{ UserId = 9102 })).Count 0
Test-Check 'create: the right user, the wrong account nothing is written' (Invoke-Action 1 (Merge-Args $create @{ AccountId = $accountB })).Count 0
Test-Check 'create: a conversation that does not exist nothing is written' (Invoke-Action 1 (Merge-Args $create @{ ConversationId = 999999999 })).Count 0
Test-Check 'create: nothing was written by the refused calls' ([int](Invoke-Sql 'SELECT COUNT(*) FROM AIAssistant.PendingAction')) 2
Test-Throws 'create: a payload that is not JSON is refused by the table' { Invoke-Action 1 (Merge-Args $create @{ ConversationId = $c2; PayloadJson = 'not json' }) } 'CK_PendingAction_PayloadJson'
Test-Throws 'create: a portal that is not diocese or parish is refused by the table' { Invoke-Action 1 (Merge-Args $create @{ ConversationId = $c2; PortalCode = 'event' }) } 'CK_PendingAction_Portal'
$big = '{"fields":{"content":"' + ('x' * 30000) + '"}}'
Test-Check 'create: a long payload is kept whole' ([int](Invoke-Sql "SELECT LEN(PayloadJson) FROM AIAssistant.PendingAction WHERE Id = $((Invoke-Action 1 (Merge-Args $create @{ ConversationId = $c2; PayloadJson = $big }))[0]['Id'])")) $big.Length

# ---- get -------------------------------------------------------------------------------------------------------------------------------------------------------
$current = $limited
Test-Check 'get: the owner reads it' (Invoke-Action 2 @{ Id = $current['Id']; UserId = 9101; AccountId = $accountA }).Count 1
Test-Check 'get: another user gets no row' (Invoke-Action 2 @{ Id = $current['Id']; UserId = 9102; AccountId = $accountA }).Count 0
Test-Check 'get: another account gets no row' (Invoke-Action 2 @{ Id = $current['Id']; UserId = 9101; AccountId = $accountB }).Count 0
Test-Check 'get: an unknown id gets no row' (Invoke-Action 2 @{ Id = 987654321; UserId = 9101; AccountId = $accountA }).Count 0

# ---- approve claim (at most once) ------------------------------------------------------------------------------------------------------------------------------
$claimArgs = @{ Id = $current['Id']; UserId = 9101; AccountId = $accountA; PortalCode = 'diocese' }
Test-Check 'claim: another user cannot claim' (Invoke-Action 3 (Merge-Args $claimArgs @{ UserId = 9102 })).Count 0
Test-Check 'claim: another portal cannot claim' (Invoke-Action 3 (Merge-Args $claimArgs @{ PortalCode = 'parish' })).Count 0
Test-Check 'claim: another account cannot claim' (Invoke-Action 3 (Merge-Args $claimArgs @{ AccountId = $accountB })).Count 0
Test-Check 'claim: the refused claims changed nothing' ([int](Invoke-Sql "SELECT Status FROM AIAssistant.PendingAction WHERE Id = $($current['Id'])")) 1
$claimed = (Invoke-Action 3 $claimArgs)[0]
Test-Check 'claim: the owner moves Pending to Executing once' "$($claimed['Status'])/$($claimed['Changed'])" '2/True'
$replay = (Invoke-Action 3 $claimArgs)[0]
Test-Check 'claim: a replay changes nothing and reports the stored state' "$($replay['Status'])/$($replay['Changed'])" '2/False'
Test-Check 'claim: an Executing row cannot be rejected' ((Invoke-Action 5 @{ Id = $current['Id']; UserId = 9101; AccountId = $accountA })[0]['Changed']) 'False'

# ---- complete --------------------------------------------------------------------------------------------------------------------------------------------------
$done = @{ Id = $current['Id']; UserId = 9101; AccountId = $accountA; Status = 3; HttpStatus = 201; ResultMessage = 'Saved successfully.'; ResultRef = '42' }
Test-Check 'complete: another user cannot complete' (Invoke-Action 4 (Merge-Args $done @{ UserId = 9102 })).Count 0
Test-Check 'complete: a status that is not Executed or Failed changes nothing' ((Invoke-Action 4 (Merge-Args $done @{ Status = 5 }))[0]['Changed']) 'False'
$completed = (Invoke-Action 4 $done)[0]
Test-Check 'complete: Executing becomes Executed with the API answer' "$($completed['Status'])/$($completed['HttpStatus'])/$($completed['ResultMessage'])/$($completed['ResultRef'])/$($completed['Changed'])" '3/201/Saved successfully./42/True'
Test-Check 'complete: a second completion changes nothing' ((Invoke-Action 4 (Merge-Args $done @{ Status = 4; HttpStatus = 500 }))[0]['Changed']) 'False'
Test-Check 'complete: the stored outcome is kept' ([int](Invoke-Sql "SELECT Status FROM AIAssistant.PendingAction WHERE Id = $($current['Id'])")) 3
Test-Check 'claim: an Executed row cannot be claimed again' ((Invoke-Action 3 $claimArgs)[0]['Changed']) 'False'
$long = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]
[void](Invoke-Action 3 @{ Id = $long['Id']; UserId = 9101; AccountId = $accountA; PortalCode = 'diocese' })
$failed = (Invoke-Action 4 @{ Id = $long['Id']; UserId = 9101; AccountId = $accountA; Status = 4; HttpStatus = 409; ResultMessage = ('m' * 600); ResultRef = $null })[0]
Test-Check 'complete: Failed keeps the code and the message cut to 500' "$($failed['Status'])/$($failed['HttpStatus'])/$($failed['ResultMessage'].Length)" '4/409/500'
Test-Check 'complete: Completing a Pending row changes nothing' ((Invoke-Action 4 @{ Id = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]['Id']; UserId = 9101; AccountId = $accountA; Status = 3; HttpStatus = 200; ResultMessage = 'x'; ResultRef = $null })[0]['Changed']) 'False'

# ---- reject and expiry -----------------------------------------------------------------------------------------------------------------------------------------
$toReject = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]
Test-Check 'reject: another user cannot reject' (Invoke-Action 5 @{ Id = $toReject['Id']; UserId = 9102; AccountId = $accountA }).Count 0
$rejected = (Invoke-Action 5 @{ Id = $toReject['Id']; UserId = 9101; AccountId = $accountA })[0]
Test-Check 'reject: Pending becomes Rejected' "$($rejected['Status'])/$($rejected['Changed'])" '5/True'
Test-Check 'reject: a second reject changes nothing' ((Invoke-Action 5 @{ Id = $toReject['Id']; UserId = 9101; AccountId = $accountA })[0]['Changed']) 'False'
Test-Check 'claim: a Rejected row cannot be claimed' ((Invoke-Action 3 @{ Id = $toReject['Id']; UserId = 9101; AccountId = $accountA; PortalCode = 'diocese' })[0]['Changed']) 'False'

$stale = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]
Invoke-Batch "UPDATE AIAssistant.PendingAction SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = $($stale['Id'])"
$late = (Invoke-Action 3 @{ Id = $stale['Id']; UserId = 9101; AccountId = $accountA; PortalCode = 'diocese' })[0]
Test-Check 'claim: an expired row is Expired and never claimed' "$($late['Status'])/$($late['Changed'])" '6/False'
$stale2 = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]
Invoke-Batch "UPDATE AIAssistant.PendingAction SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = $($stale2['Id'])"
Test-Check 'reject: an expired row is Expired, not Rejected' ((Invoke-Action 5 @{ Id = $stale2['Id']; UserId = 9101; AccountId = $accountA })[0]['Status']) 6
$stale3 = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]
Invoke-Batch "UPDATE AIAssistant.PendingAction SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = $($stale3['Id'])"
Test-Check 'get: an expired Pending row reads as Expired' ((Invoke-Action 2 @{ Id = $stale3['Id']; UserId = 9101; AccountId = $accountA })[0]['Status']) 6
$stale4 = (Invoke-Action 1 (Merge-Args $create @{ Minutes = 15 }))[0]
Invoke-Batch "UPDATE AIAssistant.PendingAction SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = $($stale4['Id'])"
Test-Check 'sweep: expires every Pending row past its time' ((Invoke-Action 6 @{})[0]['Count']) 1
Test-Check 'sweep: nothing is left to expire' ((Invoke-Action 6 @{})[0]['Count']) 0

# ---- list ------------------------------------------------------------------------------------------------------------------------------------------------------
$listed = Invoke-Action 7 @{ ConversationId = $c1; UserId = 9101; AccountId = $accountA }
Test-Check 'list: the conversation rows, oldest first' (@($listed | ForEach-Object { $_['Id'] }) -join ',') ((@($listed | ForEach-Object { $_['Id'] } | Sort-Object { [long]$_ })) -join ',')
Test-Check 'list: every row belongs to the conversation' (@($listed | Where-Object { [long]$_['ConversationId'] -ne $c1 }).Count) 0
Test-Check 'list: another user gets nothing' (Invoke-Action 7 @{ ConversationId = $c1; UserId = 9102; AccountId = $accountA }).Count 0
Test-Check 'list: another account gets nothing' (Invoke-Action 7 @{ ConversationId = $c1; UserId = 9101; AccountId = $accountB }).Count 0
Test-Throws 'an unknown ActionId throws' { Invoke-Action 99 @{} } '50001'
Test-Throws 'ActionId 0 throws' { Invoke-Action 0 @{} } '50001'

# ---- retention (script 079) ------------------------------------------------------------------------------------------------------------------------------------
Invoke-Batch "DELETE FROM AIAssistant.PendingAction; DELETE FROM AIAssistant.ConversationMessage; DELETE FROM AIAssistant.AssistantRequest; DELETE FROM AIAssistant.Conversation;"
Invoke-Batch "INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, CreatedAt, LastMessageAt) VALUES ($accountA, 9101, N'en', DATEADD(DAY, -200, SYSUTCDATETIME()), DATEADD(DAY, -200, SYSUTCDATETIME())), ($accountA, 9101, N'en', DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(DAY, -1, SYSUTCDATETIME()))"
$old = [long](Invoke-Sql "SELECT MIN(Id) FROM AIAssistant.Conversation"); $recent = [long](Invoke-Sql "SELECT MAX(Id) FROM AIAssistant.Conversation")
Invoke-Batch "INSERT INTO AIAssistant.PendingAction (AccountId, UserId, ConversationId, PortalCode, ActionCode, Title, PayloadJson, PayloadHash, Status, ExpiresAt, CreatedAt) VALUES
 ($accountA, 9101, $old, 'diocese', 'CreateAnnouncement', N'Old', N'{}', 0x$((($hash | ForEach-Object { $_.ToString('x2') }) -join '')), 3, DATEADD(DAY, -199, SYSUTCDATETIME()), DATEADD(DAY, -200, SYSUTCDATETIME())),
 ($accountA, 9101, $recent, 'diocese', 'CreateAnnouncement', N'Recent', N'{}', 0x$((($hash | ForEach-Object { $_.ToString('x2') }) -join '')), 1, DATEADD(DAY, 1, SYSUTCDATETIME()), DATEADD(DAY, -1, SYSUTCDATETIME()))"
$retention = Invoke-Proc 'usp_Retention_Manage' @{ ActionId = 1 }
Test-Check 'retention: ActionId 1 keeps its result columns' (@($retention[0].Table.Columns | ForEach-Object { $_.ColumnName }) -join ',') 'MessagesDeleted,TitlesCleared,ConversationsDeleted,RetentionDays'
Test-Check 'retention: the old proposal is removed' ([int](Invoke-Sql "SELECT COUNT(*) FROM AIAssistant.PendingAction WHERE Title = N'Old'")) 0
Test-Check 'retention: the recent proposal is kept' ([int](Invoke-Sql "SELECT COUNT(*) FROM AIAssistant.PendingAction WHERE Title = N'Recent'")) 1
Test-Check 'retention: the old empty conversation is deleted with its proposal (no foreign key error)' ([int](Invoke-Sql "SELECT COUNT(*) FROM AIAssistant.Conversation WHERE Id = $old")) 0
Test-Check 'retention: the recent conversation is kept' ([int](Invoke-Sql "SELECT COUNT(*) FROM AIAssistant.Conversation WHERE Id = $recent")) 1
Test-Check 'retention: ActionId 2 still answers' (Invoke-Proc 'usp_Retention_Manage' @{ ActionId = 2 }).Count 1
Test-Check 'retention: ActionId 6 still answers' (Invoke-Proc 'usp_Retention_Manage' @{ ActionId = 6 }).Count 1
Test-Throws 'retention: ActionId 3 stays reserved' { Invoke-Proc 'usp_Retention_Manage' @{ ActionId = 3 } } '50003'
Test-Throws 'retention: an unknown ActionId throws' { Invoke-Proc 'usp_Retention_Manage' @{ ActionId = 99 } } '50001'

# ---- object counts ---------------------------------------------------------------------------------------------------------------------------------------------
Test-Check 'indexes: the table carries its six indexes and its key' ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.PendingAction') AND name IS NOT NULL")) 6

$connection.Close()
Write-Host ''
Write-Host "$script:checks checks, $script:failures failed"
if ($script:failures -gt 0) { exit 1 }
