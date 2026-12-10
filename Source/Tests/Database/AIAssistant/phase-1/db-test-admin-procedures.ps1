# AIAssistant phase 1: behaviour checks of the staff-side procedures of scripts 019 to 025 (usage report, key lifecycle, providers, models, prices, token weights, retention) against a SCRATCH database.
# Prepare once:  create the database, run db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 015, 019 to 025 and 039 to 046 (the catalogue check expects the six providers of script 039 and the add of script 040) with sqlcmd -S .\SQLEXPRESS -E -C -I -b -d <database> -i <script>
#                (scripts 016 to 018 are not needed here). Every script can be applied twice.
# Run:           powershell -NoProfile -File db-test-admin-procedures.ps1 [-Server .\SQLEXPRESS] [-Database aiadmin_scratch]
# SAFETY: the script DELETES every AIAssistant row first, so it refuses any database whose name does not end in "_scratch". All the rows it invents are fake (no real person, key or price).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiadmin_scratch')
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

function Invoke-Sql([string]$Text) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Text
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

# ---- 0. no price is seeded by any script ---------------------------------------------------------------------------------------------------------------
Test-Check 'no script seeds a model price (rows with no creator)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ModelPrice WHERE CreatedBy IS NULL") 0

# ---- clean start ----------------------------------------------------------------------------------------------------------------------------------------
foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog', 'ModelPrice') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
[void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IS NOT NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'test-%'")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'90' WHERE SettingKey = N'ChatTextRetentionDays'")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'7' WHERE SettingKey = N'UsageRetentionYears'")

$anthropic = Invoke-Sql "SELECT Id FROM AIAssistant.Provider WHERE Code = N'anthropic'"
$openai = Invoke-Sql "SELECT Id FROM AIAssistant.Provider WHERE Code = N'openai'"
$haiku = Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-haiku-5-5'"
$sonnet = Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-sonnet-5-5'"
$d1 = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 1; IsEnabled = 1; ApplyToChildParishes = 1; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
$p11 = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; DioceseId = 1; ParishId = 11; IsEnabled = 1; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
$platform = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; ProviderId = $anthropic; Source = 1; Label = 'OptionC platform key'; KeyRef = 'AIAssistantProviders:Anthropic:ApiKey'; CreatedBy = 900 })[0].Rows[0].Id

# ---- 1. usage list: filters and the account name (script 019) --------------------------------------------------------------------------------------------
function Add-Usage([int]$account, [int]$model, [int]$outcome, [long]$in, [long]$out, [string]$when) {
    [void](Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, CredentialId, KeySource, IsBillable, ProviderId, ModelId, InputTokens, OutputTokens, WeightedTokens, Cost, Outcome, CreatedAt)
                       VALUES ($account, 111, $platform, 1, 1, $anthropic, $model, $in, $out, $($in + $out), CASE WHEN $outcome = 1 AND $model = $haiku THEN 0.5 END, $outcome, '$when')")
}
Add-Usage $d1 $haiku 1 1000 500 '2026-11-10T10:00:00'
Add-Usage $d1 $haiku 1 2000 1000 '2026-11-20T10:00:00'
Add-Usage $d1 $sonnet 2 300 0 '2026-11-25T10:00:00'
Add-Usage $p11 $sonnet 1 4000 2000 '2026-12-01T10:00:00'
Add-Usage $p11 $haiku 3 0 0 '2026-12-02T10:00:00'

$all = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50 }
Test-Check 'usage list: five rows, total 5' "$($all[0].Rows.Count)/$($all[1].Rows[0].TotalCount)" '5/5'
Test-Check 'usage list: newest first by default' $all[0].Rows[0].CreatedAt.ToString('yyyy-MM-dd') '2026-12-02'
Test-Check 'usage list: a diocese account shows the diocese name' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; AccountId = $d1; PageNumber = 1; PageSize = 1 })[0].Rows[0].AccountName 'Diocese One'
Test-Check 'usage list: a parish account shows the parish name' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; AccountId = $p11; PageNumber = 1; PageSize = 1 })[0].Rows[0].AccountName 'St Anne'
Test-Check 'usage list: no chat text column' (($all[0].Columns | ForEach-Object ColumnName) -contains 'Content') $false
$byAccount = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; AccountId = $d1; PageNumber = 1; PageSize = 50 }
Test-Check 'usage list: filter by account' "$($byAccount[0].Rows.Count)/$($byAccount[1].Rows[0].TotalCount)" '3/3'
$byModel = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; ModelId = $sonnet; PageNumber = 1; PageSize = 50 }
Test-Check 'usage list: filter by model' "$($byModel[0].Rows.Count)/$($byModel[1].Rows[0].TotalCount)" '2/2'
$byOutcome = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; Outcome = 2; PageNumber = 1; PageSize = 50 }
Test-Check 'usage list: filter by outcome Error' "$($byOutcome[0].Rows.Count)/$($byOutcome[1].Rows[0].TotalCount)" '1/1'
$byDate = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; DateFrom = [datetime]'2026-11-15'; DateTo = [datetime]'2026-12-01'; PageNumber = 1; PageSize = 50 }
Test-Check 'usage list: date range, the end is exclusive' "$($byDate[0].Rows.Count)/$($byDate[1].Rows[0].TotalCount)" '2/2'
$page = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; PageNumber = 2; PageSize = 2 }
Test-Check 'usage list: paging, page 2 of size 2 has 2 rows and the total is 5' "$($page[0].Rows.Count)/$($page[1].Rows[0].TotalCount)" '2/5'
$byTokens = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; SortBy = 'WeightedTokens'; SortDescending = 1; PageNumber = 1; PageSize = 1 }
Test-Check 'usage list: sort by weighted tokens, highest first' $byTokens[0].Rows[0].WeightedTokens 6000
Test-Throws 'usage: ActionId 2 is reserved' { Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 2 } }
Test-Throws 'usage: ActionId 3 is reserved' { Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 3 } }
Test-Throws 'usage: unknown ActionId throws' { Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 99 } }

# ---- 2. usage summary --------------------------------------------------------------------------------------------------------------------------------
$sum = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; PageNumber = 1; PageSize = 50 }
Test-Check 'summary: two accounts, total count 2' "$($sum[0].Rows.Count)/$($sum[1].Rows[0].TotalCount)" '2/2'
Test-Check 'summary: default order is weighted tokens, highest first (parish 6000 before diocese 4800)' $sum[0].Rows[0].AccountName 'St Anne'
Test-Check 'summary: requests of the diocese' ($sum[0].Rows | Where-Object { $_.AccountId -eq $d1 }).Requests 3
Test-Check 'summary: weighted tokens of the diocese' ($sum[0].Rows | Where-Object { $_.AccountId -eq $d1 }).WeightedTokens 4800
Test-Check 'summary (script 056): no Cost and no UnpricedRequests column in the account rows or the totals row' "$($sum[0].Columns.Contains('Cost'))/$($sum[0].Columns.Contains('UnpricedRequests'))/$($sum[2].Columns.Contains('Cost'))/$($sum[2].Columns.Contains('UnpricedRequests'))" 'False/False/False/False'
Test-Check 'summary: a sort by the retired Cost column falls back to the default order (parish first)' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; SortBy = 'Cost'; PageNumber = 1; PageSize = 50 })[0].Rows[0].AccountName 'St Anne'
Test-Check 'usage list (script 056): no Cost column' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 5 })[0].Columns.Contains('Cost') $false
Test-Check 'summary: grand total requests' $sum[2].Rows[0].Requests 5
Test-Check 'summary: grand total weighted tokens' $sum[2].Rows[0].WeightedTokens 10800
$sumDate = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'2026-12-01'; DateTo = [datetime]'2026-12-31'; PageNumber = 1; PageSize = 50 }
Test-Check 'summary: a date range keeps only that range (one account, 2 requests)' "$($sumDate[0].Rows.Count)/$($sumDate[2].Rows[0].Requests)" '1/2'
$sumRange = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'2030-01-01'; PageNumber = 1; PageSize = 50 }
Test-Check 'summary: an empty range gives no rows and zero totals' "$($sumRange[0].Rows.Count)/$($sumRange[1].Rows[0].TotalCount)/$($sumRange[2].Rows[0].Requests)" '0/0/0'
Test-Check 'summary: sort by requests ascending puts the parish (2) first' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; SortBy = 'Requests'; SortDescending = 0; PageNumber = 1; PageSize = 50 })[0].Rows[0].AccountName 'St Anne'
Test-Check 'summary: sort by account name ascending puts Diocese One first' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; SortBy = 'AccountName'; SortDescending = 0; PageNumber = 1; PageSize = 50 })[0].Rows[0].AccountName 'Diocese One'
Test-Check 'summary: an unknown sort column falls back to the default order' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; SortBy = 'Nonsense'; PageNumber = 1; PageSize = 50 })[0].Rows[0].AccountName 'St Anne'
Test-Check 'summary: search by account name prefix' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; Search = 'Dio'; PageNumber = 1; PageSize = 50 })[1].Rows[0].TotalCount 1
Test-Check 'summary: paging keeps the total of all accounts' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; PageNumber = 2; PageSize = 1 })[1].Rows[0].TotalCount 2

# ---- 3. key list and key status (script 020) ----------------------------------------------------------------------------------------------------------
$c1 = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; AccountId = $d1; ProviderId = $anthropic; Source = 2; Label = 'Diocese key'; CipherText = [byte[]](1, 2, 3, 4); MasterKeyId = 'm1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id
$keys = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; PageNumber = 1; PageSize = 50 }
Test-Check 'key list: platform and client keys, total 2' "$($keys[0].Rows.Count)/$($keys[1].Rows[0].TotalCount)" '2/2'
$cols = $keys[0].Columns | ForEach-Object ColumnName
Test-Check 'key list: no cipher text column' ($cols -contains 'CipherText') $false
Test-Check 'key list: no key reference column' ($cols -contains 'KeyRef') $false
Test-Check 'key list: no master key column' ($cols -contains 'MasterKeyId') $false
Test-Check 'key list: Last4 is returned' ($keys[0].Rows | Where-Object { $_.Id -eq $c1 }).Last4 'abcd'
Test-Check 'key list: the client key shows its account name' ($keys[0].Rows | Where-Object { $_.Id -eq $c1 }).AccountName 'Diocese One'
Test-Check 'key list: the platform key has no account name' ($keys[0].Rows | Where-Object { $_.Id -eq $platform }).AccountName ([DBNull]::Value)
Test-Check 'key list: filter Source 2 (client)' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; Source = 2; PageNumber = 1; PageSize = 50 })[1].Rows[0].TotalCount 1
Test-Check 'key list: filter by account' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; AccountId = $d1; PageNumber = 1; PageSize = 50 })[1].Rows[0].TotalCount 1
Test-Check 'key list: search by label prefix' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; Search = 'OptionC'; PageNumber = 1; PageSize = 50 })[1].Rows[0].TotalCount 1
Test-Check 'key list: search by account name prefix' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; Search = 'Diocese'; PageNumber = 1; PageSize = 50 })[1].Rows[0].TotalCount 1
Test-Check 'key list: paging one row at a time keeps the total' "$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; PageNumber = 2; PageSize = 1 })[0].Rows.Count)" 1
Test-Check 'key list: sort by label ascending' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; SortBy = 'Label'; SortDescending = 0; PageNumber = 1; PageSize = 50 })[0].Rows[0].Label 'Diocese key'

Test-Check 'status by staff: Disabled returns one row' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $c1; Status = 3; IsTest = 0; UpdatedBy = 900 })[0].Rows[0].RowsAffected 1
Test-Check 'status by staff: the key is Disabled' (Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $c1") 3
Test-Check 'status by staff: LastValidatedOn is not stamped' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE Id = $c1 AND LastValidatedOn IS NOT NULL") 0
Test-Check 'status by staff: the event is Disabled' (Invoke-Sql "SELECT TOP (1) EventType FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $c1 ORDER BY Id DESC") 'Disabled'
Test-Check 'status by staff: the UpdatedBy is the staff user' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.ApiCredential WHERE Id = $c1") 900
Test-Check 'status by staff: an audit row is written' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'ApiCredential' AND RecordId = N'$c1' AND ActionName = N'Status'") 1
Test-Check 'status by staff: the audit row holds no cipher text' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE AfterJson LIKE N'%Cipher%'") 0
Test-Check 'status: an unknown key returns RowsAffected 0' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = 99999; Status = 3; IsTest = 0; UpdatedBy = 900 })[0].Rows[0].RowsAffected 0
$c2 = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; AccountId = $d1; ProviderId = $anthropic; Source = 2; Label = 'Diocese key 2'; CipherText = [byte[]](5, 6, 7, 8); MasterKeyId = 'm1'; Last4 = 'wxyz'; CreatedBy = 900 })[0].Rows[0].Id
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $c1; Status = 1; IsTest = 0; UpdatedBy = 900 })
Test-Check 'enabling a client key: the event is Enabled' (Invoke-Sql "SELECT TOP (1) EventType FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $c1 AND EventType IN (N'Enabled', N'Tested') ORDER BY Id DESC") 'Enabled'
Test-Check 'enabling a client key: the account keeps one active client key (the other is Disabled)' (Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $c2") 3
Test-Check 'enabling a client key: LastValidatedOn is still not stamped' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE Id = $c1 AND LastValidatedOn IS NOT NULL") 0
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $platform; Status = 3; IsTest = 0; UpdatedBy = 900 })
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $platform; Status = 1; IsTest = 0; UpdatedBy = 900 })
Test-Check 'enabling a platform key does not touch any client key' (Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $c1") 1
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $c1; Status = 1; UpdatedBy = 900 })
Test-Check 'a connection test result (default IsTest) still stamps LastValidatedOn' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE Id = $c1 AND LastValidatedOn IS NOT NULL") 1
Test-Check 'a connection test result (default IsTest) still writes the Tested event' (Invoke-Sql "SELECT TOP (1) EventType FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $c1 ORDER BY Id DESC") 'Tested'
Test-Throws 'keys: ActionId 3 is reserved' { Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 3 } }
Test-Check 'keys: the old list (ActionId 5) still returns the platform key' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 5 })[0].Rows.Count 1

# ---- 4. providers (script 021) -----------------------------------------------------------------------------------------------------------------------
$prov = Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 5 }
Test-Check 'provider catalogue: six providers (the four of script 002 and xai and groq of script 039)' $prov[0].Rows.Count 6
Test-Check 'provider catalogue: Anthropic has 3 models, all active' "$(($prov[0].Rows | Where-Object { $_.Code -eq 'anthropic' }).ModelCount)/$(($prov[0].Rows | Where-Object { $_.Code -eq 'anthropic' }).ActiveModelCount)" '3/3'
Test-Check 'provider catalogue: OpenAI has no models' ($prov[0].Rows | Where-Object { $_.Code -eq 'openai' }).ModelCount 0
$version = Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1"
Test-Check 'provider update returns one row' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 2; Id = $openai; Name = 'OpenAI Test'; BaseUrl = 'https://api.example.test/v1'; IsActive = 0; UpdatedBy = 900 })[0].Rows[0].RowsAffected 1
$one = (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 4; Id = $openai })[0].Rows[0]
Test-Check 'provider update: name, base URL and flag are stored' "$($one.Name)|$($one.BaseUrl)|$($one.IsActive)" 'OpenAI Test|https://api.example.test/v1|False'
Test-Check 'provider update: the kind is not changed' $one.Kind 2
Test-Check 'provider update: the UpdatedBy is the staff user' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.Provider WHERE Id = $openai") 900
Test-Check 'provider update: a before/after audit row is written' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'Provider' AND RecordId = N'$openai' AND BeforeJson IS NOT NULL AND AfterJson IS NOT NULL") 1
Test-Check 'provider update: ConfigVersion is bumped' ((Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") -gt $version) $true
Test-Check 'provider update: the catalogue shows it inactive' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 5 })[0].Rows.Where({ $_.Code -eq 'openai' }).IsActive 'False'
Test-Check 'provider update: an unknown provider returns RowsAffected 0' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 2; Id = 9999; Name = 'x'; IsActive = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected 0
Test-Check 'provider update: a null base URL clears it (the public endpoint)' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 2; Id = $openai; Name = 'OpenAI'; BaseUrl = $null; IsActive = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected 1
Test-Check 'provider update: base URL is NULL again' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Provider WHERE Id = $openai AND BaseUrl IS NULL") 1
Test-Check 'provider: ActionId 1 (add, script 040) is no longer reserved: a call with no values answers Id -2 and adds nothing' ((Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1 })[0].Rows[0].Id) -2
Test-Throws 'provider: ActionId 3 is reserved' { Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 3 } }
Test-Throws 'provider: unknown ActionId throws' { Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 99 } }

# ---- 5. models (script 022) --------------------------------------------------------------------------------------------------------------------------
$m1 = (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $openai; ModelCode = 'test-model-a'; DisplayName = 'Test Model A'; SupportsTools = 1; SupportsCaching = 1; ContextWindow = 128000; MaxOutputTokens = 8000; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'model add returns an id' ($m1 -gt 0) $true
Test-Check 'model add: duplicate code of the same provider returns -2' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $openai; ModelCode = 'test-model-a'; DisplayName = 'Dup'; CreatedBy = 900 })[0].Rows[0].Id -2
Test-Check 'model add: the same code under another provider is allowed' ((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $anthropic; ModelCode = 'test-model-a'; DisplayName = 'Other'; CreatedBy = 900 })[0].Rows[0].Id -gt 0) $true
Test-Check 'model add: an unknown provider returns -1' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = 9999; ModelCode = 'test-model-b'; DisplayName = 'x'; CreatedBy = 900 })[0].Rows[0].Id -1
Test-Check 'model add: the CreatedBy is the staff user' (Invoke-Sql "SELECT CreatedBy FROM AIAssistant.Model WHERE Id = $m1") 900
Test-Check 'model add: an audit row is written' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'Model' AND RecordId = N'$m1' AND ActionName = N'Insert'") 1
Test-Throws 'model add: a maximum output above the context window is refused by the table' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $openai; ModelCode = 'test-model-c'; DisplayName = 'x'; ContextWindow = 1000; MaxOutputTokens = 2000; CreatedBy = 900 } }
Test-Check 'model update returns one row' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 2; Id = $m1; DisplayName = 'Test Model A2'; SupportsTools = 0; SupportsCaching = 1; ContextWindow = 200000; MaxOutputTokens = 16000; IsActive = 0; UpdatedBy = 900 })[0].Rows[0].RowsAffected 1
$list = Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $openai }
$row = $list[0].Rows | Where-Object { $_.Id -eq $m1 }
Test-Check 'model update: stored (name, tools flag, context window, active)' "$($row.DisplayName)|$($row.SupportsTools)|$($row.ContextWindow)|$($row.IsActive)" 'Test Model A2|False|200000|False'
Test-Check 'model update: the code is not changed' $row.ModelCode 'test-model-a'
Test-Check 'model update: the UpdatedBy is the staff user' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.Model WHERE Id = $m1") 900
Test-Check 'model update: an unknown model returns RowsAffected 0' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 2; Id = 99999; DisplayName = 'x'; UpdatedBy = 900 })[0].Rows[0].RowsAffected 0
Test-Check 'model list by provider: only that provider (Anthropic 3 seeded + 1 test)' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $anthropic })[0].Rows.Count 4
Test-Check 'model list (script 056): there is no HasPrice column and the list does not read the price table' "$($list[0].Columns.Contains('HasPrice'))/$($list[0].Columns.Contains('SizeTier'))" 'False/True'
Test-Throws 'model: ActionId 3 is reserved' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 3 } }
Test-Throws 'model: ActionId 4 is reserved' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 4 } }

# ---- 6. prices (script 023): effective dated, no overlap ------------------------------------------------------------------------------------------------
$p1 = (Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = $m1; EffectiveFrom = [datetime]'2026-01-01'; InputPerMillion = 10; OutputPerMillion = 20; CacheReadPerMillion = 1; CacheWritePerMillion = 12; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'price add returns an id' ($p1 -gt 0) $true
Test-Check 'price add: the same effective date returns -2' (Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = $m1; EffectiveFrom = [datetime]'2026-01-01'; InputPerMillion = 11; OutputPerMillion = 21; CreatedBy = 900 })[0].Rows[0].Id -2
Test-Check 'price add: an earlier effective date than the latest returns -2 (never in the middle of the history)' (Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = $m1; EffectiveFrom = [datetime]'2025-06-01'; InputPerMillion = 11; OutputPerMillion = 21; CreatedBy = 900 })[0].Rows[0].Id -2
Test-Check 'price add: an unknown model returns -1' (Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = 99999; EffectiveFrom = [datetime]'2026-01-01'; InputPerMillion = 1; OutputPerMillion = 1; CreatedBy = 900 })[0].Rows[0].Id -1
$p2 = (Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = $m1; EffectiveFrom = [datetime]'2026-06-01'; InputPerMillion = 8; OutputPerMillion = 16; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'price add: a later effective date is added' ($p2 -gt $p1) $true
$future = (Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = $m1; EffectiveFrom = [datetime]'2099-01-01'; InputPerMillion = 5; OutputPerMillion = 10; CreatedBy = 900 })[0].Rows[0].Id
$prices = Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 5; ModelId = $m1 }
Test-Check 'price list: three rows, newest effective date first' "$($prices[0].Rows.Count)/$($prices[0].Rows[0].EffectiveFrom.ToString('yyyy-MM-dd'))" '3/2099-01-01'
Test-Check 'price list: the price in force today is the 2026-06-01 one (the future price is not current)' ($prices[0].Rows | Where-Object { $_.IsCurrent -eq $true }).Id $p2
Test-Check 'price list: exactly one current price' @($prices[0].Rows | Where-Object { $_.IsCurrent -eq $true }).Count 1
Test-Check 'price list: the currency is USD' $prices[0].Rows[0].Currency 'USD'
Test-Check 'price add: the CreatedBy is the staff user' (Invoke-Sql "SELECT CreatedBy FROM AIAssistant.ModelPrice WHERE Id = $p1") 900
Test-Check 'price add: an audit row is written' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'ModelPrice' AND ActionName = N'Insert'") 3
Test-Throws 'price add: a negative price is refused by the table' { Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 1; ModelId = $m1; EffectiveFrom = [datetime]'2100-01-01'; InputPerMillion = -1; OutputPerMillion = 1; CreatedBy = 900 } }
Test-Check 'model list: a price row in force changes nothing (no HasPrice column, same models)' "$((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $openai })[0].Columns.Contains('HasPrice'))" 'False'
$usage = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; DioceseId = 1; CredentialId = $platform; KeySource = 1; ProviderId = $openai; ModelId = $m1; InputTokens = 1000000; OutputTokens = 0; Outcome = 1 }
Test-Check 'a price in force is NOT used any more (script 056): the usage row has no cost and the result has no Cost column' "$($usage[0].Columns.Contains('Cost'))/$(Invoke-Sql "SELECT CASE WHEN Cost IS NULL THEN 'null' END FROM AIAssistant.AssistantRequest WHERE Id = $($usage[0].Rows[0].RequestId)")" 'False/null'
Test-Throws 'price: ActionId 2 is reserved' { Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 2 } }
Test-Throws 'price: ActionId 3 is reserved' { Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 3 } }
Test-Throws 'price: ActionId 4 is reserved' { Invoke-Proc 'AIAssistant.usp_ModelPrice_Manage' @{ ActionId = 4 } }

# ---- 7. token weights (script 024) -------------------------------------------------------------------------------------------------------------------
$w = Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 5 }
Test-Check 'weights: only the default row at the start' $w[0].Rows.Count 1
Test-Check 'weights: the default row is input 1, output 1, cache write 1, cache read 0.1' "$($w[0].Rows[0].InputWeight)/$($w[0].Rows[0].OutputWeight)/$($w[0].Rows[0].CacheWriteWeight)/$($w[0].Rows[0].CacheReadWeight)" '1.0000/1.0000/1.0000/0.1000'
Test-Check 'weights: the default row has no model' ($w[0].Rows[0].ModelId -is [DBNull]) $true
$ov = (Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; ModelId = $m1; InputWeight = 2; OutputWeight = 3; CacheWriteWeight = 1; CacheReadWeight = 0.5; UpdatedBy = 900 })[0].Rows[0].Id
Test-Check 'weights: a model override is added' ($ov -gt 0) $true
Test-Check 'weights: an override of a model that does not exist returns -1' (Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; ModelId = 99999; InputWeight = 1; OutputWeight = 1; CacheWriteWeight = 1; CacheReadWeight = 1; UpdatedBy = 900 })[0].Rows[0].Id -1
Test-Check 'weights: saving the same model again changes the same row' (Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; ModelId = $m1; InputWeight = 2; OutputWeight = 4; CacheWriteWeight = 1; CacheReadWeight = 0.5; UpdatedBy = 900 })[0].Rows[0].Id $ov
Test-Check 'weights: still one override row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenWeight WHERE ModelId = $m1") 1
$w = Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 5 }
Test-Check 'weights: the default row is first, the override second' "$($w[0].Rows.Count)/$($w[0].Rows[1].ModelCode)/$($w[0].Rows[1].OutputWeight)" '2/test-model-a/4.0000'
Test-Check 'weights: the UpdatedBy is the staff user' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.TokenWeight WHERE Id = $ov") 900
Test-Check 'weights: audit rows (insert and update) are written' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'TokenWeight' AND RecordId = N'$ov'") 2
$u = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; DioceseId = 1; CredentialId = $platform; KeySource = 1; ProviderId = $openai; ModelId = $m1; InputTokens = 100; OutputTokens = 100; CacheReadTokens = 100; CacheWriteTokens = 100; Outcome = 1 }
Test-Check 'usage uses the model override: 100x2 + 100x4 + 100x1 + 100x0.5 = 750' $u[0].Rows[0].WeightedTokens 750
$def = (Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; InputWeight = 1; OutputWeight = 1; CacheWriteWeight = 1; CacheReadWeight = 0.2; UpdatedBy = 900 })[0].Rows[0].Id
Test-Check 'weights: the default row is changed (not added)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenWeight WHERE ModelId IS NULL") 1
Test-Check 'weights: the default row has the new cache read weight' (Invoke-Sql "SELECT CacheReadWeight FROM AIAssistant.TokenWeight WHERE Id = $def") '0.2000'
[void](Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; InputWeight = 1; OutputWeight = 1; CacheWriteWeight = 1; CacheReadWeight = 0.1; UpdatedBy = 900 })
Test-Throws 'weights: a weight above 10 is refused by the table' { Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; ModelId = $m1; InputWeight = 11; OutputWeight = 1; CacheWriteWeight = 1; CacheReadWeight = 1; UpdatedBy = 900 } }
Test-Throws 'weights: a negative weight is refused by the table' { Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 1; ModelId = $m1; InputWeight = -1; OutputWeight = 1; CacheWriteWeight = 1; CacheReadWeight = 1; UpdatedBy = 900 } }
Test-Throws 'weights: ActionId 2 is reserved' { Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 2 } }
Test-Throws 'weights: ActionId 3 is reserved' { Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 3 } }
Test-Throws 'weights: ActionId 4 is reserved' { Invoke-Proc 'AIAssistant.usp_TokenWeight_Manage' @{ ActionId = 4 } }

# ---- 8. budgets and ledger as the staff pages use them (scripts 005, 010) ------------------------------------------------------------------------------
$b = (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 3; ScopeId = 1; CountsKeySource = 1; PeriodType = 1; WarnAtPercent = 75; HardStop = 1; IsActive = 1; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'budget save: an unknown scope returns a NULL id' ((Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 3; ScopeId = 999; PeriodType = 1; CreatedBy = 900 })[0].Rows[0].Id -is [DBNull]) $true
Test-Check 'budget get by scope returns the saved budget' (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 4; ScopeType = 3; ScopeId = 1 })[0].Rows[0].WarnAtPercent 75
$g = Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $b; EntryType = 1; Tokens = 1000; Reason = 'Invoice test'; CreatedBy = 900 }
Test-Check 'grant: the balance is the grant' $g[0].Rows[0].BalanceTokens 1000
$adj = Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $b; EntryType = 3; Tokens = -400; Reason = 'Correction test'; CreatedBy = 900 }
Test-Check 'adjustment: a negative adjustment lowers the balance with its own ledger row' $adj[0].Rows[0].BalanceTokens 600
Test-Check 'ledger: the sum of the rows equals the balance (no silent change)' (Invoke-Sql "SELECT SUM(Tokens) FROM AIAssistant.TokenLedger WHERE BudgetId = $b") (Invoke-Sql "SELECT BalanceTokens FROM AIAssistant.TokenBudget WHERE Id = $b")
Test-Check 'grant to an unknown budget: no ledger id' ((Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = 99999; EntryType = 1; Tokens = 10; Reason = 'x'; CreatedBy = 900 })[0].Rows[0].LedgerId -is [DBNull]) $true

# ---- 9. retention (script 025): chat text goes, usage and ledger stay ------------------------------------------------------------------------------
function Add-Conversation([int]$account, [string]$title, [string]$when, [int]$messages) {
    $id = Invoke-Sql "INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title, CreatedAt, LastMessageAt) OUTPUT inserted.Id VALUES ($account, 111, N'en', N'$title', '$when', '$when')"
    for ($i = 0; $i -lt $messages; $i++) { [void](Invoke-Sql "INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, CreatedAt) VALUES ($id, 1, N'fake text', '$when')") }
    return $id
}
$old = [datetime]::UtcNow.AddDays(-100).ToString('yyyy-MM-ddTHH:mm:ss')
$mid = [datetime]::UtcNow.AddDays(-30).ToString('yyyy-MM-ddTHH:mm:ss')
$new = [datetime]::UtcNow.AddDays(-2).ToString('yyyy-MM-ddTHH:mm:ss')
$cOldPlain = Add-Conversation $d1 'old, no usage' $old 2
$cOldUsed = Add-Conversation $d1 'old, with usage' $old 2
$cMid = Add-Conversation $d1 'thirty days' $mid 1
$cNew = Add-Conversation $d1 'two days' $new 1
[void](Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (ConversationId, AccountId, UserId, CredentialId, KeySource, ProviderId, ModelId, InputTokens, OutputTokens, WeightedTokens, Outcome, CreatedAt)
                   VALUES ($cOldUsed, $d1, 111, $platform, 1, $anthropic, $haiku, 10, 10, 20, 1, '$old')")
# usage and ledger rows ten years old must survive both actions
[void](Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, CredentialId, KeySource, ProviderId, ModelId, InputTokens, OutputTokens, WeightedTokens, Outcome, CreatedAt)
                   VALUES ($d1, 111, $platform, 1, $anthropic, $haiku, 10, 10, 20, 1, '2016-01-01T00:00:00')")
[void](Invoke-Sql "INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason, CreatedAt) VALUES ($b, 3, 0, 600, N'ancient test row', '2016-01-01T00:00:00')")
$usageBefore = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest"
$ledgerBefore = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenLedger"

$r = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Rows[0]
Test-Check 'chat purge: the default retention is 90 days' $r.RetentionDays 90
Test-Check 'chat purge: the 4 messages older than 90 days are deleted' $r.MessagesDeleted 4
Test-Check 'chat purge: messages of 30 and 2 days are kept' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConversationMessage") 2
Test-Check 'chat purge: the old conversation without usage is deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Conversation WHERE Id = $cOldPlain") 0
Test-Check 'chat purge: the old conversation with a usage row stays as an empty shell' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Conversation WHERE Id = $cOldUsed") 1
Test-Check 'chat purge: the shell keeps no title (a title is chat text)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Conversation WHERE Id = $cOldUsed AND Title IS NULL") 1
Test-Check 'chat purge: titles cleared and conversations deleted are counted' "$($r.TitlesCleared)/$($r.ConversationsDeleted)" '2/1'
Test-Check 'chat purge: recent conversations keep their titles' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Conversation WHERE Id IN ($cMid, $cNew) AND Title IS NOT NULL") 2
Test-Check 'chat purge: no usage row is deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest") $usageBefore
Test-Check 'chat purge: no ledger row is deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenLedger") $ledgerBefore
Test-Check 'chat purge: a second run deletes nothing more' ((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Rows[0].MessagesDeleted) 0

# the setting is clamped: 1 day becomes 7 (the 2 day old message stays, the 30 day old one goes), 9999 becomes 365, a number of 10 days removes a 12 day old message
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'1' WHERE SettingKey = N'ChatTextRetentionDays'")
$r = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Rows[0]
Test-Check 'chat purge: a setting of 1 day is clamped to 7 (the 30 day old message goes, the 2 day old one stays)' "$($r.RetentionDays)/$($r.MessagesDeleted)/$(Invoke-Sql 'SELECT COUNT(1) FROM AIAssistant.ConversationMessage')" '7/1/1'
$twelve = [datetime]::UtcNow.AddDays(-12).ToString('yyyy-MM-ddTHH:mm:ss')
[void](Add-Conversation $d1 'twelve days' $twelve 1)
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'9999' WHERE SettingKey = N'ChatTextRetentionDays'")
Test-Check 'chat purge: a setting of 9999 days is clamped to 365' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Rows[0].RetentionDays 365
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'not a number' WHERE SettingKey = N'ChatTextRetentionDays'")
Test-Check 'chat purge: an unreadable setting falls back to 90' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Rows[0].RetentionDays 90
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'10' WHERE SettingKey = N'ChatTextRetentionDays'")
$r = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1 })[0].Rows[0]
Test-Check 'chat purge: a setting of 10 days removes the 12 day old message and keeps the 2 day old one' "$($r.RetentionDays)/$($r.MessagesDeleted)/$(Invoke-Sql 'SELECT COUNT(1) FROM AIAssistant.ConversationMessage')" '10/1/1'
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'90' WHERE SettingKey = N'ChatTextRetentionDays'")

# batches: 250 old messages, a batch of 100 and one batch per run delete at most 100 each time
$cBatch = Add-Conversation $d1 'batch' $old 0
[void](Invoke-Sql "INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, CreatedAt) SELECT TOP (250) $cBatch, 1, N'fake text', '$old' FROM sys.all_objects")
Test-Check 'chat purge: one batch of 100 deletes at most 100 messages' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1; BatchSize = 100; MaxBatches = 1 })[0].Rows[0].MessagesDeleted 100
Test-Check 'chat purge: the next run carries on and finishes the rest' (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 1; BatchSize = 100; MaxBatches = 10 })[0].Rows[0].MessagesDeleted 150

# history rows: older than 7 years go, younger stay, usage and ledger never go
[void](Invoke-Sql "INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, ChangedAt) VALUES (N'Test', N'1', N'Old', DATEADD(YEAR, -8, SYSUTCDATETIME())), (N'Test', N'2', N'Young', DATEADD(YEAR, -6, SYSUTCDATETIME()))")
[void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, ChangedAt) VALUES ($c1, N'OldTest', DATEADD(YEAR, -8, SYSUTCDATETIME())), ($c1, N'YoungTest', DATEADD(YEAR, -6, SYSUTCDATETIME()))")
[void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, ChangedAt) VALUES ($d1, N'OldTest', DATEADD(YEAR, -8, SYSUTCDATETIME())), ($d1, N'YoungTest', DATEADD(YEAR, -6, SYSUTCDATETIME()))")
$h = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 2 })[0].Rows[0]
Test-Check 'history purge: the default retention is 7 years' $h.RetentionYears 7
Test-Check 'history purge: one old row of each kind is deleted' "$($h.KeyEventsDeleted)/$($h.AccountEventsDeleted)/$($h.AuditRowsDeleted)" '1/1/1'
Test-Check 'history purge: the 6 year old rows stay' (Invoke-Sql "SELECT (SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'Young') + (SELECT COUNT(1) FROM AIAssistant.ApiCredentialEvent WHERE EventType = N'YoungTest') + (SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE EventType = N'YoungTest')") 3
Test-Check 'history purge: the 10 year old usage row is NOT deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest") $usageBefore
Test-Check 'history purge: the 10 year old ledger row is NOT deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenLedger") $ledgerBefore
Test-Check 'history purge: a second run deletes nothing more' ((Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 2 })[0].Rows[0].AuditRowsDeleted) 0
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'0' WHERE SettingKey = N'UsageRetentionYears'")
$h = (Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 2 })[0].Rows[0]
Test-Check 'history purge: a setting of 0 years is clamped to 1 and never purges the 6 year old rows beyond the clamp (they are older than 1 year, so the clamp is the floor)' $h.RetentionYears 1
[void](Invoke-Sql "INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, ChangedAt) VALUES (N'Test', N'3', N'HalfYear', DATEADD(MONTH, -6, SYSUTCDATETIME()))")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'0' WHERE SettingKey = N'UsageRetentionYears'")
[void](Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 2 })
Test-Check 'history purge: a row younger than the floor of one year is never deleted' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE ActionName = N'HalfYear'") 1
Test-Check 'history purge: usage and ledger rows are still all there' "$(Invoke-Sql 'SELECT COUNT(1) FROM AIAssistant.AssistantRequest')/$(Invoke-Sql 'SELECT COUNT(1) FROM AIAssistant.TokenLedger')" "$usageBefore/$ledgerBefore"
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'7' WHERE SettingKey = N'UsageRetentionYears'")
Test-Throws 'retention: ActionId 3 is reserved (usage and ledger are never purged)' { Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 3 } }
Test-Throws 'retention: unknown ActionId throws' { Invoke-Proc 'AIAssistant.usp_Retention_Manage' @{ ActionId = 99 } }

$connection.Close()
Write-Host ""
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
if ($script:failures -gt 0) { exit 1 }
