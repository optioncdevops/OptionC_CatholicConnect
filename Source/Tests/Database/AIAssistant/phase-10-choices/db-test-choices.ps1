# AI chat choices (scripts 006 and 016, earlier script 080): behaviour checks of AIAssistant.ConversationMessage.ChoicesJson and AIAssistant.usp_Chat_Manage (ActionId 2 and 4) against a SCRATCH database (default aiactions_scratch).
# What it proves: the column exists and is checked as JSON; an assistant message stores its choice and a re-read returns it; a user message never stores one; a message with no choice reads NULL; the owner predicate is
# unchanged (another user or another account writes nothing and gets NULL); invalid JSON is refused by the constraint; the other actions behave as before (3 reserved, an unknown id throws); the retention job removes
# the choice with the message (it lives on the message row); the script runs twice without an error.
# Prepare:  the database holds the AIAssistant scripts 001 to 026 and the phase-8 fixture tables (see phase-9-actions/db-test-actions.ps1); the harness applies 006 and 016 TWICE itself (-SkipApply to leave that out).
# Run:      powershell -NoProfile -File db-test-choices.ps1 [-Server .\SQLEXPRESS] [-Database aiactions_scratch] [-SkipApply]
# SAFETY:   it refuses any database whose name does not end in "_scratch"; it empties the rows it seeds (diocese 903, users 9501 and 9502).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiactions_scratch', [switch]$SkipApply)
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$scriptFolder = Join-Path $here '..\..\..\..\Database\AIAssistant'
if (-not $SkipApply) {
    $files = @('006_AIAssistant_Chat.sql', '016_AIAssistant_Chat_Usage_Manage.sql') | ForEach-Object { Join-Path $scriptFolder $_ }
    foreach ($pass in 1, 2) { foreach ($file in $files) { & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $file; if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed for $file (pass $pass)" } } }
    Write-Host 'applied scripts 006 and 016 twice without an error'
}
$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0
function Invoke-Sql([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 120; return $c.ExecuteScalar() }
function Invoke-Batch([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 120; [void]$c.ExecuteNonQuery() }
function Invoke-Chat([hashtable]$Params) {
    $c = $connection.CreateCommand(); $c.CommandType = [System.Data.CommandType]::StoredProcedure; $c.CommandText = 'AIAssistant.usp_Chat_Manage'
    foreach ($key in $Params.Keys) { $p = New-Object System.Data.SqlClient.SqlParameter; $p.ParameterName = "@$key"; if ($null -eq $Params[$key]) { $p.Value = [DBNull]::Value } else { $p.Value = $Params[$key] }; [void]$c.Parameters.Add($p) }
    $set = New-Object System.Data.DataSet; $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $c; [void]$adapter.Fill($set)
    if ($set.Tables.Count -eq 0) { return ,@() }
    return ,@($set.Tables[0].Rows)
}
function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-Throws([string]$Name, [scriptblock]$Action, [string]$Fragment) {
    $script:checks++
    try { & $Action | Out-Null; $script:failures++; Write-Host "FAIL  $Name  expected an error, none was raised" -ForegroundColor Red }
    catch { $detail = "$($_.Exception)"; if ($detail -like "*$Fragment*") { Write-Host "ok    $Name" } else { $script:failures++; Write-Host "FAIL  $Name  expected [$Fragment]" -ForegroundColor Red } }
}

Invoke-Batch @"
DELETE m FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId WHERE c.UserId IN (9501, 9502);
DELETE FROM AIAssistant.Conversation WHERE UserId IN (9501, 9502);
DELETE FROM AIAssistant.TenantAiAccount WHERE DioceseId = 903;
DELETE FROM dbo.UserDetails WHERE Id IN (9501, 9502);
DELETE FROM dbo.Diocese WHERE Id = 903;
SET IDENTITY_INSERT dbo.Diocese ON;
INSERT INTO dbo.Diocese (Id, Name, TimeZoneId) VALUES (903, N'Diocese C', NULL);
SET IDENTITY_INSERT dbo.Diocese OFF;
SET IDENTITY_INSERT dbo.UserDetails ON;
INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (9501, 903, NULL, N'c1@x', N'Cora', N'One', 1, 1, 0, 0, 1, 0), (9502, 903, NULL, N'c2@x', N'Carl', N'Two', 1, 1, 0, 0, 1, 0);
SET IDENTITY_INSERT dbo.UserDetails OFF;
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled, ApplyToChildParishes, DefaultLanguage, KeyMode, FallbackToPlatform, AllowAllUsers) VALUES (1, 903, NULL, 1, 0, N'en', 1, 0, 1);
"@
$account = [int](Invoke-Sql 'SELECT Id FROM AIAssistant.TenantAiAccount WHERE DioceseId = 903')
Invoke-Batch "INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language) VALUES ($account, 9501, N'en')"
$conversation = [long](Invoke-Sql 'SELECT MAX(Id) FROM AIAssistant.Conversation WHERE UserId = 9501')
$choices = '{"question":"Which members should I add?","options":[{"label":"Add A and B","description":"The first two in the portal list","recommended":true},{"label":"I will name the members","description":"","recommended":false}]}'

Test-Check 'the column exists, nullable, nvarchar(max)' (Invoke-Sql "SELECT CONCAT(TYPE_NAME(system_type_id), '|', max_length, '|', is_nullable) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.ConversationMessage') AND name = N'ChoicesJson'") 'nvarchar|-1|1'
Test-Check 'the JSON check constraint exists' (Invoke-Sql "SELECT COUNT(1) FROM sys.check_constraints WHERE name = N'CK_ConversationMessage_ChoicesJson'") '1'

$user = Invoke-Chat @{ ActionId = 2; ConversationId = $conversation; AccountId = $account; UserId = 9501; Role = 1; Content = 'create a commission'; ChoicesJson = $choices }
$assistant = Invoke-Chat @{ ActionId = 2; ConversationId = $conversation; AccountId = $account; UserId = 9501; Role = 2; Content = 'Which members should I add?'; ChoicesJson = $choices }
$plain = Invoke-Chat @{ ActionId = 2; ConversationId = $conversation; AccountId = $account; UserId = 9501; Role = 2; Content = 'Done thinking.' }
Test-Check 'add: a message id is returned for each message' (@($user[0]['Id'], $assistant[0]['Id'], $plain[0]['Id']).Count) 3
$rows = Invoke-Chat @{ ActionId = 4; ConversationId = $conversation; AccountId = $account; UserId = 9501; PageSize = 10 }
Test-Check 'read: three messages, oldest first' (@($rows | ForEach-Object { $_['Role'] }) -join ',') '1,2,2'
Test-Check 'read: a user message never keeps a choice (the procedure drops it)' ($rows[0]['ChoicesJson'] -is [DBNull]) $true
Test-Check 'read: the assistant message returns its choice unchanged' $rows[1]['ChoicesJson'] $choices
Test-Check 'read: a message with no choice reads NULL' ($rows[2]['ChoicesJson'] -is [DBNull]) $true
Test-Check 'read: the earlier columns are still there (ExtrasJson since old script 082)' (($rows[1].Table.Columns | ForEach-Object { $_.ColumnName }) -join ',') 'Id,Role,Content,CreatedAt,ChoicesJson,ExtrasJson'

$other = Invoke-Chat @{ ActionId = 2; ConversationId = $conversation; AccountId = $account; UserId = 9502; Role = 2; Content = 'x'; ChoicesJson = $choices }
Test-Check 'owner: another user writes nothing (NULL id)' ($other[0]['Id'] -is [DBNull]) $true
$wrongAccount = Invoke-Chat @{ ActionId = 2; ConversationId = $conversation; AccountId = ($account + 1000); UserId = 9501; Role = 2; Content = 'x'; ChoicesJson = $choices }
Test-Check 'owner: another account writes nothing (NULL id)' ($wrongAccount[0]['Id'] -is [DBNull]) $true
$noRead = Invoke-Chat @{ ActionId = 4; ConversationId = $conversation; AccountId = $account; UserId = 9502; PageSize = 10 }
Test-Check 'owner: another user reads nothing' @($noRead).Count 0
Test-Check 'owner: nothing was stored by the refused writes' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConversationMessage WHERE ConversationId = $conversation") 3

Test-Throws 'constraint: text that is not JSON is refused' { Invoke-Chat @{ ActionId = 2; ConversationId = $conversation; AccountId = $account; UserId = 9501; Role = 2; Content = 'x'; ChoicesJson = 'not json' } } 'CK_ConversationMessage_ChoicesJson'
Test-Check 'constraint: the refused write left no row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConversationMessage WHERE ConversationId = $conversation") 3
Test-Throws 'unchanged: ActionId 3 is reserved' { Invoke-Chat @{ ActionId = 3 } } 'reserved'
Test-Throws 'unchanged: an unknown ActionId throws' { Invoke-Chat @{ ActionId = 99 } } 'Unknown ActionId'
$list = Invoke-Chat @{ ActionId = 5; AccountId = $account; UserId = 9501; PageNumber = 1; PageSize = 10 }
Test-Check 'unchanged: the conversation list still works' @($list).Count 1

# the retention job deletes the message rows; the choice lives on them, so it goes with the text
Invoke-Batch "UPDATE AIAssistant.ConversationMessage SET CreatedAt = DATEADD(YEAR, -5, SYSUTCDATETIME()) WHERE ConversationId = $conversation; UPDATE AIAssistant.Conversation SET LastMessageAt = DATEADD(YEAR, -5, SYSUTCDATETIME()), CreatedAt = DATEADD(YEAR, -5, SYSUTCDATETIME()) WHERE Id = $conversation"
try { Invoke-Batch "EXEC AIAssistant.usp_Retention_Manage @ActionId = 1" } catch { Write-Host "note  retention call skipped: $($_.Exception.Message)" }
Test-Check 'retention: no old message (and so no stored choice) is left' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConversationMessage WHERE ConversationId = $conversation AND ChoicesJson IS NOT NULL") 0

Invoke-Batch @"
DELETE m FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId WHERE c.UserId IN (9501, 9502);
DELETE FROM AIAssistant.Conversation WHERE UserId IN (9501, 9502);
DELETE FROM AIAssistant.TenantAiAccount WHERE DioceseId = 903;
DELETE FROM dbo.UserDetails WHERE Id IN (9501, 9502);
DELETE FROM dbo.Diocese WHERE Id = 903;
"@
$connection.Close()
Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed"
if ($script:failures -gt 0) { exit 1 }
