# AIAssistant phase 1, chat slice: behaviour checks of script 026 (usp_Access_ResolveAccount) and of the statements and procedures the chat and the staff calls to the provider use, against a SCRATCH database.
# Prepare once:  create the database, run db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 026 with sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i <script>
#                (run every script twice; 016 to 018 are needed for the packs, 019 to 025 for the key status change). The SQL text of the four QueryText statements is read from QueryText.cs, so the text tested is the text shipped.
# Run:           powershell -NoProfile -File db-test-chat.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY: the script DELETES the AIAssistant account, key, usage, chat and knowledge catalog rows first, so it refuses any database whose name does not end in "_scratch". All data it invents is fake (no real person, key or price).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0
$queryText = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\..\..\..\Backend\src\Services\AIAssistant\CatholicConnect.AIAssistant.Infrastructure\QueryText.cs'))

function Get-QueryText([string]$Name) {
    $m = [regex]::Match($queryText, 'public const string ' + $Name + ' = "(?<sql>[^"]*)";')
    if (-not $m.Success) { throw "QueryText.$Name not found" }
    return $m.Groups['sql'].Value
}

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

function Invoke-Query([string]$Text, [hashtable]$Params) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Text
    foreach ($key in $Params.Keys) { [void]$command.Parameters.AddWithValue('@' + $key, $Params[$key]) }
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command
    $table = New-Object System.Data.DataTable
    [void]$adapter.Fill($table)
    return , $table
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

# ---- clean start -------------------------------------------------------------------------------------------------------------------------------------
foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
foreach ($t in 'KnowledgeFileRule', 'KnowledgeRelation', 'KnowledgeAction', 'KnowledgeField') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "UPDATE AIAssistant.KnowledgePage SET ParentId = NULL")
foreach ($t in 'KnowledgePage', 'KnowledgeEndpoint', 'KnowledgeTerm', 'KnowledgeVersion') { [void](Invoke-Sql "DELETE FROM AIAssistant.$t") }
[void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'test-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'test-%'")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")

$anthropic = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Provider WHERE Code = N'anthropic'")
$openai = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Provider WHERE Code = N'openai'")
$haiku = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-haiku-5-5'")
$sonnet = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-sonnet-5-5'")

# usp_TenantAccount_Manage ActionId 2 replaces every column, so each update names the whole account: the defaults of this test with the changes given.
$script:platform = $null
function Update-Account([int]$id, [hashtable]$over) {
    $p = @{ ActionId = 2; Id = $id; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'es'; AssistantName = 'Maria'; KeyMode = 1; FallbackToPlatform = 0; PlatformCredentialId = $script:platform; UpdatedBy = 900 }
    foreach ($k in $over.Keys) { $p[$k] = $over[$k] }
    return Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' $p
}
function ResolveUser([int]$d, $p, [int]$u) { return Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = $d; ParishId = $p; UserId = $u } }
function ResolveAccount([int]$a) { return Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $a } }

# ---- 1. usp_Access_ResolveAccount: the chain with no user check -------------------------------------------------------------------------------------
Test-Check 'resolve account: an unknown account -> 1 NoAccount' (ResolveAccount 999999)[0].Rows[0].ReasonCode 1
Test-Check 'resolve account: two result sets (the row and the budgets)' (ResolveAccount 999999).Count 2

$d1 = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 1; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'es'; AssistantName = 'Maria'; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
$p11 = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; DioceseId = 1; ParishId = 11; IsEnabled = 1; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
[void](Update-Account $d1 @{ AssistantName = 'Maria' })
$platform = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; ProviderId = $anthropic; Source = 1; Label = 'OptionC platform key'; KeyRef = 'main-platform-key'; CreatedBy = 900 })[0].Rows[0].Id
$script:platform = $platform
Test-Check 'resolve account: a platform-key account with no key chosen -> 4 NoKey' (ResolveAccount $d1)[0].Rows[0].ReasonCode 4
[void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 8; Id = $d1; CredentialId = $platform; CreatedBy = 900 })   # since script 051 the platform key is LINKED to the account (PlatformCredentialId is ignored)
Test-Check 'resolve account: a platform key with no limit has NO limit -> 0 Ok (reason 7 NoBudget is retired)' (ResolveAccount $d1)[0].Rows[0].ReasonCode 0
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $platform; TokenLimit = 1000; LimitPeriod = 1; UpdatedBy = 900 })   # the limit lives on the key (script 053); 1000 is under the reserve of 2000
Test-Check 'resolve account: a key limit under the reserve -> 6 LimitReached' (ResolveAccount $d1)[0].Rows[0].ReasonCode 6
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $platform; TokenLimit = 100000; LimitPeriod = 1; UpdatedBy = 900 })
$ok = ResolveAccount $d1
Test-Check 'resolve account: a higher key limit releases the block -> 0 Ok' $ok[0].Rows[0].ReasonCode 0
Test-Check 'resolve account: the account itself (no user)' $ok[0].Rows[0].AccountId $d1
Test-Check 'resolve account: the diocese and no parish of a diocese account' "$($ok[0].Rows[0].AccountDioceseId)/$($ok[0].Rows[0].AccountParishId -is [DBNull])" '1/True'
Test-Check 'resolve account: the default model is the setting, from the database' $ok[0].Rows[0].ModelCode 'claude-haiku-5-5'
Test-Check 'resolve account: provider kind Anthropic and key source platform' "$($ok[0].Rows[0].ProviderKind)/$($ok[0].Rows[0].KeySource)" '1/1'
Test-Check 'resolve account: the key and the base URL (NULL = public endpoint)' "$($ok[0].Rows[0].CredentialId -eq $platform)/$($ok[0].Rows[0].BaseUrl -is [DBNull])" 'True/True'
Test-Check 'resolve account: no user language' ($ok[0].Rows[0].UserLanguage -is [DBNull]) $true
Test-Check 'resolve account: the account default language and name' "$($ok[0].Rows[0].DefaultLanguage)/$($ok[0].Rows[0].AssistantName)" 'es/Maria'
Test-Check 'resolve account: one budget listed (the key limit)' "$($ok[1].Rows.Count)/$($ok[1].Rows[0].ScopeType)" '1/1'
Test-Check 'resolve account: a parish account carries the diocese from dbo.Parish and its parish' ("$((ResolveAccount $p11)[0].Rows[0].AccountDioceseId)/$((ResolveAccount $p11)[0].Rows[0].AccountParishId)") '1/11'
[void](Update-Account $d1 @{ IsEnabled = 0 })
Test-Check 'resolve account: a switched-off account -> 2 Disabled' (ResolveAccount $d1)[0].Rows[0].ReasonCode 2
[void](Update-Account $d1 @{ IsEnabled = 1 })

# parity with the user chain: the same account gives the same key, model and reason as usp_Access_Resolve for an allowed diocese-level user (101)
[void](Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 2; AccountId = $d1; UserIds = '101'; GrantedBy = 900; RevokedBy = 900 })
$user = ResolveUser 1 $null 101
Test-Check 'parity: the user chain says Ok too' $user[0].Rows[0].ReasonCode 0
Test-Check 'parity: the same credential, model and provider kind' "$($user[0].Rows[0].CredentialId)/$($user[0].Rows[0].ModelCode)/$($user[0].Rows[0].ProviderKind)" "$($ok[0].Rows[0].CredentialId)/$($ok[0].Rows[0].ModelCode)/$($ok[0].Rows[0].ProviderKind)"
Test-Check 'parity: the user chain returns the full row for the chat service (account, key, provider, model, support texts)' ((@('AccountId', 'CredentialId', 'KeySource', 'ProviderId', 'ProviderKind', 'ModelId', 'ModelCode', 'IsWarning', 'SupportContactTextEn', 'SupportContactTextEs', 'Tone', 'AccountDioceseId', 'AccountParishId') | Where-Object { $user[0].Columns.Contains($_) }).Count) 13

# client key: invalid key -> 5, no key -> 4, active client key -> Ok with source 2 and no budget needed
[void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 9; Id = $d1; CredentialId = $platform; IsActive = 0; UpdatedBy = 900 })   # unlink the platform key: the account has no key at all
Test-Check 'resolve account: the platform key unlinked and no client key -> 4 NoKey' (ResolveAccount $d1)[0].Rows[0].ReasonCode 4
$cipher = [byte[]](1..40)
$client = (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $d1; ProviderId = $anthropic; Label = 'Client'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'resolve account: an active client key -> 0 Ok, source 2' "$((ResolveAccount $d1)[0].Rows[0].ReasonCode)/$((ResolveAccount $d1)[0].Rows[0].KeySource)" '0/2'

# ---- 2. the key read for use and the connection test status (usp_ApiCredential_Manage 4 and 2) -------------------------------------------------------
$use = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = $client }
Test-Check 'key for use: the cipher text, provider kind and status' "$(($use[0].Rows[0].CipherText).Length)/$($use[0].Rows[0].ProviderKind)/$($use[0].Rows[0].Status)/$($use[0].Rows[0].Source)" '40/1/1/2'
Test-Check 'key for use: a second result set with the allowed models' $use.Count 2
Test-Check 'key for use: the platform key has the name, no cipher text' "$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = $platform })[0].Rows[0].KeyRef)/$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = $platform })[0].Rows[0].CipherText -is [DBNull])" 'main-platform-key/True'
Test-Check 'key for use: an unknown key gives no row' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = 999999 })[0].Rows.Count 0
$failed = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $client; Status = 2; IsTest = 1; UpdatedBy = $null })[0].Rows[0].RowsAffected
Test-Check 'a refused key is marked Invalid by the system (no staff user) and the validation time is stamped' "$failed/$(Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $client")/$(Invoke-Sql "SELECT CASE WHEN LastValidatedOn IS NOT NULL THEN 1 ELSE 0 END FROM AIAssistant.ApiCredential WHERE Id = $client")" '1/2/1'
Test-Check 'the event of a refusal is Failed and has no user' "$(Invoke-Sql "SELECT TOP (1) EventType FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $client ORDER BY Id DESC")/$(Invoke-Sql "SELECT CASE WHEN ChangedBy IS NULL THEN 1 ELSE 0 END FROM AIAssistant.ApiCredentialEvent WHERE Id = (SELECT MAX(Id) FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $client)")" 'Failed/1'
Test-Check 'resolve account: an invalid client key -> 5 KeyInvalid' (ResolveAccount $d1)[0].Rows[0].ReasonCode 5
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $client; Status = 1; IsTest = 1; UpdatedBy = 900 })
Test-Check 'an accepted test marks the key Active again (event Tested, staff user)' "$(Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $client")/$(Invoke-Sql "SELECT TOP (1) EventType FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $client ORDER BY Id DESC")" '1/Tested'
Test-Check 'the cipher text is in no history or audit row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE AfterJson LIKE N'%CipherText%' OR BeforeJson LIKE N'%CipherText%'") 0

# ---- 3. the model of a connection test (QueryText.AIKeyTestModel) ---------------------------------------------------------------------------------------
$modelSql = Get-QueryText 'AIKeyTestModel'
$m1 = Invoke-Query $modelSql @{ ProviderId = $anthropic; Id = $client }
Test-Check 'key test model: the default model of the provider, from the database' "$($m1.Rows[0].ModelCode)/$($m1.Rows[0].ModelId -eq $haiku)" 'claude-haiku-5-5/True'
[void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 0 WHERE Id = $haiku")
Test-Check 'key test model: an inactive default model is skipped, the lowest active one is used' (Invoke-Query $modelSql @{ ProviderId = $anthropic; Id = $client }).Rows[0].ModelId ([int](Invoke-Sql "SELECT MIN(Id) FROM AIAssistant.Model WHERE ProviderId = $anthropic AND IsActive = 1"))
[void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 1 WHERE Id = $haiku")
[void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId) VALUES ($client, $sonnet)")
Test-Check 'key test model: a key that allows one model uses only that one' (Invoke-Query $modelSql @{ ProviderId = $anthropic; Id = $client }).Rows[0].ModelId $sonnet
Test-Check 'key test model: a provider with no model gives no row' (Invoke-Query $modelSql @{ ProviderId = $openai; Id = $client }).Rows.Count 0

# ---- 4. usage of a portal chat call and of a staff test message (usp_Usage_Manage 1) -------------------------------------------------------------------
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $client")
# (since script 051 KeyMode is ignored: nothing to switch back)
$conv = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; Language = 'en'; Title = 'How do I add a family?' })[0].Rows[0].Id
$chat = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; ConversationId = $conv; AccountId = $d1; UserId = 111; DioceseId = 1; ParishId = 11; CredentialId = $platform; KeySource = 1; ProviderId = $anthropic; ModelId = $haiku;
        InputTokens = 120; OutputTokens = 30; CacheReadTokens = 400; CacheWriteTokens = 50; LatencyMs = 250; Outcome = 1; ErrorCode = $null }
Test-Check 'chat usage: weighted = 120 + 30 + 50 + 400 x 0.1 = 240 (computed in SQL)' $chat[0].Rows[0].WeightedTokens 240
Test-Check 'chat usage: platform key is billable' (Invoke-Sql "SELECT IsBillable FROM AIAssistant.AssistantRequest WHERE Id = $($chat[0].Rows[0].RequestId)") $true
Test-Check 'chat usage: the key limit is debited by the weighted tokens' $chat[1].Rows[0].BalanceTokens 99760
Test-Check 'chat usage: the row holds no chat text column' ((Invoke-Query "SELECT * FROM AIAssistant.AssistantRequest WHERE 1 = 0" @{}).Columns.Contains('Content')) $false
$staff = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; ConversationId = $null; AccountId = $d1; UserId = 0; DioceseId = 1; ParishId = $null; CredentialId = $platform; KeySource = 1; ProviderId = $anthropic; ModelId = $haiku;
        InputTokens = 20; OutputTokens = 10; LatencyMs = 90; Outcome = 1 }
Test-Check 'staff test usage: recorded against the account with user 0 and no conversation' "$(Invoke-Sql "SELECT CONCAT(UserId, '/', CASE WHEN ConversationId IS NULL THEN 'none' END) FROM AIAssistant.AssistantRequest WHERE Id = $($staff[0].Rows[0].RequestId)")" '0/none'
Test-Check 'staff test usage: the key limit is debited (30 tokens)' $staff[1].Rows[0].BalanceTokens 99730
$client2 = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; DioceseId = 1; ParishId = 11; CredentialId = $client; KeySource = 2; ProviderId = $anthropic; ModelId = $haiku; InputTokens = 100; OutputTokens = 0; Outcome = 1 }
Test-Check 'client key usage: not billable' (Invoke-Sql "SELECT IsBillable FROM AIAssistant.AssistantRequest WHERE Id = $($client2[0].Rows[0].RequestId)") $false
$err = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; DioceseId = 1; ParishId = 11; CredentialId = $platform; KeySource = 1; ProviderId = $anthropic; ModelId = $haiku; InputTokens = 0; OutputTokens = 0; LatencyMs = 40; Outcome = 2; ErrorCode = 'RateLimited' }
Test-Check 'error usage: zero tokens, outcome 2, the error code, no debit' "$($err[0].Rows[0].WeightedTokens)/$(Invoke-Sql "SELECT Outcome FROM AIAssistant.AssistantRequest WHERE Id = $($err[0].Rows[0].RequestId)")/$(Invoke-Sql "SELECT ErrorCode FROM AIAssistant.AssistantRequest WHERE Id = $($err[0].Rows[0].RequestId)")/$($err[1].Rows.Count)" '0/2/RateLimited/0'
Test-Check 'a rule code is stored as the error code of an answered call (max 50 characters)' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; ConversationId = $conv; AccountId = $d1; UserId = 111; DioceseId = 1; ParishId = 11; CredentialId = $platform; KeySource = 1; ProviderId = $anthropic; ModelId = $haiku; InputTokens = 10; OutputTokens = 5; Outcome = 1; ErrorCode = 'RESTRICTED_NEVER_LEAVES' })[0].Rows[0].WeightedTokens 15

# ---- 5. the user's own conversations (usp_Chat_Manage and the owned-conversation statement) -----------------------------------------------------------
[void](Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $d1; UserId = 111; Role = 1; Content = 'How do I add a family?' })
[void](Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $d1; UserId = 111; Role = 2; Content = 'Open /families and choose Add.' })
$ownedSql = Get-QueryText 'AIChatConversationOwned'
Test-Check 'owned conversation: the owner reads the header' (Invoke-Query $ownedSql @{ Id = $conv; UserId = 111 }).Rows.Count 1
Test-Check 'owned conversation: another user gets no row (tenant and user isolation)' (Invoke-Query $ownedSql @{ Id = $conv; UserId = 112 }).Rows.Count 0
Test-Check 'owned conversation: the header carries the account the chat compares with' (Invoke-Query $ownedSql @{ Id = $conv; UserId = 111 }).Rows[0].AccountId $d1
Test-Check 'messages: another user reads none' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $d1; UserId = 112; PageSize = 10 })[0].Rows.Count 0
Test-Check 'messages: the owner reads two, oldest first' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $d1; UserId = 111; PageSize = 10 })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $d1; UserId = 111; PageSize = 10 })[0].Rows[0].Role)" '2/1'
Test-Check 'add message: another user cannot add to the conversation (NULL id)' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $d1; UserId = 112; Role = 1; Content = 'x' })[0].Rows[0].Id -is [DBNull]) $true
$list = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 111; AccountId = $d1; PageNumber = 1; PageSize = 20 }
Test-Check 'list: the user sees the own conversation, the total count is in the second set' "$($list[0].Rows.Count)/$($list[1].Rows[0].TotalCount)" '1/1'
Test-Check 'list: another user sees none' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 112; AccountId = $d1; PageNumber = 1; PageSize = 20 })[0].Rows.Count 0
Test-Check 'list: filtered by another account gives none' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 111; AccountId = $p11; PageNumber = 1; PageSize = 20 })[0].Rows.Count 0
Test-Check 'add message: the same user on ANOTHER account cannot add to the conversation (NULL id)' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $p11; UserId = 111; Role = 1; Content = 'x' })[0].Rows[0].Id -is [DBNull]) $true
Test-Check 'add message: no account given adds nothing (the account scope is mandatory)' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; UserId = 111; Role = 1; Content = 'x' })[0].Rows[0].Id -is [DBNull]) $true
Test-Check 'messages: the same user on ANOTHER account reads none' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $p11; UserId = 111; PageSize = 10 })[0].Rows.Count 0
Test-Check 'messages: no account given reads none' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; UserId = 111; PageSize = 10 })[0].Rows.Count 0
Test-Check 'list: no account given lists none and counts none' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 111; PageNumber = 1; PageSize = 20 })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 111; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount)" '0/0'
Test-Check 'list: the same user on another account counts none' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 111; AccountId = $p11; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount 0
Test-Throws 'chat text is never deleted by a procedure (ActionId 3 is reserved)' { Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 3; ConversationId = $conv; UserId = 111 } }

# ---- 6. the rules pack and the Published page pack (usp_Guardrail_Manage 7, usp_Knowledge_Manage 9) and the published routes --------------------------------
$rules = Invoke-Proc 'AIAssistant.usp_Guardrail_Manage' @{ ActionId = 7; PortalScope = 'parish' }
$baseline = 'NO_PERMANENT_DELETE', 'TENANT_ISOLATION', 'NO_SECRETS', 'RESTRICTED_NEVER_LEAVES', 'OWN_RIGHT_REQUIRED', 'CONFIRM_BEFORE_CHANGE', 'RULES_NOT_CHANGEABLE', 'CATALOG_ONLY', 'ALLOWED_USER_ONLY'
Test-Check 'rules pack: every one of the nine locked rules is a locked line (R|L|CODE|), so the service does not fail closed' (($baseline | Where-Object { $rules[0].Rows[0].PackText.Contains("R|L|$_|") }).Count) 9
Test-Check 'rules pack: the legend and the configuration version come with it' "$($rules[0].Rows[0].LegendText.Length -gt 50)/$($rules[0].Rows[0].ConfigVersion -gt 0)" 'True/True'

$catalogPage = '{"code":"families","parent":"people","kind":1,"route":"/families","titleEn":"Families","titleEs":"Familias","purposeEn":"Lists the families of the parish.","sortOrder":1}'
$catalogEvents = '{"code":"events","parent":"people","kind":1,"route":"/events","titleEn":"Events","titleEs":"Eventos","purposeEn":"Lists the events.","sortOrder":2}'
$catalogModule = '{"code":"people","kind":0,"titleEn":"People","titleEs":"Personas","purposeEn":"Group.","sortOrder":0}'
$v = (Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' @{ ActionId = 1; PortalCode = 'parish'; BuildLabel = 'chat test'; UserId = 900 })[0].Rows[0].Id
[void](Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' @{ ActionId = 2; VersionId = $v; Json = "[$catalogPage,$catalogEvents,$catalogModule]" })
$routesSql = Get-QueryText 'AIChatPublishedRoutes'
Test-Check 'published routes: nothing from a Draft' (Invoke-Query $routesSql @{ PortalCode = 'parish' }).Rows.Count 0
Test-Check 'hot read: nothing from a Draft' (Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' @{ ActionId = 9; PortalCode = 'parish'; RoutePath = '/families' })[0].Rows.Count 0
$publish = Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' @{ ActionId = 8; VersionId = $v; UserId = 900 }
Test-Check 'publish: the version is Published' ($publish[0].Rows[0].Id -gt 0) $true
$routes = Invoke-Query $routesSql @{ PortalCode = 'parish' }
Test-Check 'published routes: the two pages (the module has no route)' (($routes.Rows | ForEach-Object RoutePath | Sort-Object) -join ',') '/events,/families'
Test-Check 'published routes: another portal has none' (Invoke-Query $routesSql @{ PortalCode = 'diocese' }).Rows.Count 0
$hot = Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' @{ ActionId = 9; PortalCode = 'parish'; RoutePath = '/families' }
Test-Check 'hot read: the pack of the page' "$($hot[0].Rows.Count)/$($hot[0].Rows[0].PackText.StartsWith('P|/families|Families|Familias|'))" '1/True'
Test-Check 'hot read: an unknown route gives no pack' (Invoke-Proc 'AIAssistant.usp_Knowledge_Manage' @{ ActionId = 9; PortalCode = 'parish'; RoutePath = '/nothing' })[0].Rows.Count 0

# ---- 7. the names of other organizations in an answer (QueryText.AIChatForeignTenantNames) -----------------------------------------------------------
$foreignSql = Get-QueryText 'AIChatForeignTenantNames'
Test-Check 'foreign names: a parish user (diocese 1, parish 11): another diocese and other parishes are found' (((Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 11; ReplyText = 'See Diocese Two and St Paul for it, also St John.' }).Rows | ForEach-Object Name | Sort-Object) -join ',') 'Diocese Two,St John,St Paul'
Test-Check 'foreign names: the own parish and the own diocese are not foreign' (Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 11; ReplyText = 'Diocese One and St Anne are yours.' }).Rows.Count 0
Test-Check 'foreign names: a diocese-level user owns every parish of the diocese (only another diocese and its parishes count)' (((Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 0; ReplyText = 'St Anne, St Paul, Diocese Two and St John.' }).Rows | ForEach-Object Name | Sort-Object) -join ',') 'Diocese Two,St John'
Test-Check 'foreign names: a text with no name finds none' (Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 11; ReplyText = 'Open the families list.' }).Rows.Count 0
Test-Check 'foreign names: names shorter than six characters are never matched' (Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 11; ReplyText = 'abc' }).Rows.Count 0
Test-Check 'foreign names: a congregation, a congregation province and a seminary are always foreign to a diocese or parish user (script set 2026-12-08)' (((Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 11; ReplyText = 'Ask Sisters of Mercy, the Province of Saint Joseph and Holy Cross Seminary.' }).Rows | ForEach-Object { $_.Name } | Sort-Object) -join '|') 'Holy Cross Seminary|Province of Saint Joseph|Sisters of Mercy'
Test-Check 'foreign names: a deleted congregation is never found' (Invoke-Query $foreignSql @{ DioceseId = 1; ParishId = 11; ReplyText = 'Ask the Deleted Congregation.' }).Rows.Count 0
$allSql = Get-QueryText 'AIChatAllTenantNames'
$allNames = @((Invoke-Query $allSql @{}).Rows | ForEach-Object { $_.Name })
Test-Check 'all names: the dioceses, parishes, congregations, provinces and seminaries that are not deleted are listed' (($allNames | Where-Object { $_ -in @('Diocese One', 'Diocese Two', 'St Anne', 'St Paul', 'St John', 'Sisters of Mercy', 'Province of Saint Joseph', 'Holy Cross Seminary') }).Count) 8
Test-Check 'all names: a deleted organization is left out' (@($allNames | Where-Object { $_ -eq 'Deleted Congregation' }).Count) 0
Test-Check 'all names: every name has at least four characters and each is listed once' "$(@($allNames | Where-Object { $_.Length -lt 4 }).Count)/$($allNames.Count -eq @($allNames | Select-Object -Unique).Count)" '0/True'

Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
$connection.Close()
if ($script:failures -gt 0) { exit 1 }
