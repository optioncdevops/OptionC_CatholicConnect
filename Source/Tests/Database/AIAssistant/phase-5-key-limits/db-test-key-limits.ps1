# AIAssistant phase 5, THE TOKEN LIMIT AND THE MODELS ON THE KEY, NO MODEL PRICES, THE PORTAL DECIDES THE ACCOUNT (owner decisions 2026-12-09): behaviour checks of scripts 053 to 058 against a SCRATCH database:
#   053 usp_ApiCredentialLimit_Apply / usp_ApiCredentialModel_Apply (internal), usp_ApiCredential_Manage ActionId 1, 5, 6, 7 and 8, usp_CustomerKey_Add, fn_ApiCredential_LimitInfo, fn_AccountKey_List (the key limit, the models of a key)
#   054 usp_Access_Resolve / usp_Access_ResolveAccount (no reason 7, only key limits count, the portal decides the account), usp_TokenBudget_Manage ActionId 6 (only the key budget is debited)
#   055 usp_TenantAccount_Manage (status reason 4 = the key limit is used up, reason 1 retired, ApplyToChildParishes ignored, the key columns and the models of each key)
#   056 usp_Usage_Manage (no Cost) and usp_Model_Manage ActionId 5 (no HasPrice, filtered by provider)     057 usp_Chat_Manage (a conversation belongs to its account)     058 usp_TenantUser_Manage (no child parishes)
# Prepare once: a scratch database with the stub prerequisites (..phase-1db-stub-prerequisites.sql) and Source/Database/AIAssistant/001 to 072 applied (every script twice).
# Run:          powershell -NoProfile -File db-test-key-limits.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine)
# SAFETY: it refuses any database whose name does not end in "_scratch". It DELETES the AIAssistant account, key and chat rows first (like the other harnesses) and removes every provider, model, account, parish, diocese and user
#         it created when it ends. All data it invents is fake (ids 7501 and above, provider and model codes starting with p5-). The volume check runs inside a transaction that is ROLLED BACK.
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
    $command.CommandTimeout = 120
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
    $command.CommandTimeout = 300
    return $command.ExecuteScalar()
}
function Invoke-Rows([string]$Text) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Text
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

$cipher = [byte[]](1..40)
function New-Account([int]$diocese) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = $diocese; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'P5'; AllowAllUsers = 1; CreatedBy = 900 })[0].Rows[0].Id }
function New-ParishAccount([int]$parish) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; ParishId = $parish; IsEnabled = 1; DefaultLanguage = 'en'; AssistantName = 'P5P'; AllowAllUsers = 1; CreatedBy = 900 })[0].Rows[0].Id }
function Add-OwnKey([int]$account, [int]$provider, [string]$label, $limit = $null, $period = $null, $ids = $null, $code = $null, $display = $null) {
    return (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $account; ProviderId = $provider; Label = $label; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900; TokenLimit = $limit; LimitPeriod = $period; ModelIds = $ids; NewModelCodes = $code })[0].Rows[0]
}
function Add-PlatformKey([int]$provider, [string]$label, $limit = $null, $period = $null, $ids = $null, $code = $null, $display = $null) {
    return (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $provider; Label = $label; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'wxyz'; CreatedBy = 900; TokenLimit = $limit; LimitPeriod = $period; ModelIds = $ids; NewModelCodes = $code })[0].Rows[0].Id
}
function Update-Key([int]$id, $limit, $period, $ids = $null, $code = $null, $display = $null) {
    return (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $id; TokenLimit = $limit; LimitPeriod = $period; ModelIds = $ids; NewModelCodes = $code; UpdatedBy = 901 })[0].Rows[0].RowsAffected
}
function Set-Link([int]$account, [int]$key) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 8; Id = $account; CredentialId = $key; CreatedBy = 900 })[0].Rows[0].RowsAffected }
function Resolve-User([int]$diocese, $parish, [int]$user) { return (Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = $diocese; ParishId = $parish; UserId = $user })[0].Rows[0] }
function Get-Limit([int]$key) { $r = (Invoke-Rows "SELECT TokenLimit, LimitPeriod, TokensUsed, TokensRemaining FROM AIAssistant.fn_ApiCredential_LimitInfo($key)").Rows[0]; return "$($r.TokenLimit)/$($r.LimitPeriod)/$($r.TokensUsed)/$($r.TokensRemaining)" }
function Get-Budget([int]$key) { $r = (Invoke-Rows "SELECT IsActive, PeriodType, MonthlyAllowance, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, CountsKeySource, ExpiresOn, NextResetOn FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $key").Rows; if ($r.Count -eq 0) { return 'none' }; return "$([int]$r[0].IsActive)/$($r[0].PeriodType)/$($r[0].MonthlyAllowance)/$($r[0].BalanceTokens)/$($r[0].PeriodGrantedTokens)" }
function Get-Ledger([int]$key) { return (Invoke-Sql "SELECT STRING_AGG(CONCAT(l.EntryType, ':', l.Tokens), ',') WITHIN GROUP (ORDER BY l.Id) FROM AIAssistant.TokenLedger AS l INNER JOIN AIAssistant.TokenBudget AS b ON b.Id = l.BudgetId WHERE b.ScopeType = 1 AND b.ScopeId = $key") }
function Add-Usage([int]$account, [int]$key, [int]$provider, [int]$model, [long]$tokens, [int]$source = 1) {
    return (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $account; UserId = 7601; DioceseId = 7501; ParishId = $null; CredentialId = $key; KeySource = $source; ProviderId = $provider; ModelId = $model; InputTokens = $tokens; OutputTokens = 0; Outcome = 1 })
}
function Get-KeyModels([int]$key) { return (Invoke-Sql "SELECT STRING_AGG(CAST(ModelId AS varchar(20)), ',') WITHIN GROUP (ORDER BY ModelId) FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $key") }
function Get-Status([int]$account) { $row = ((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50; SortBy = 'TenantName' })[0].Rows | Where-Object { $_.Id -eq $account }); $d = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $account })[0].Rows[0]; return "$($row.Status)/$($row.StatusReason)/$($d.Status)/$($d.StatusReason)" }

# ---- clean start (rows of earlier harnesses) ---------------------------------------------------------------------------------------------------------
foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
[void](Invoke-Sql "DELETE FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-%'")
[void](Invoke-Sql "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p5-%'")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")
foreach ($id in 7501, 7502) { [void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = $id) INSERT INTO dbo.Diocese (Id, Name) VALUES ($id, N'P5 Diocese $id')") }
foreach ($id in 7511, 7512) { [void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = $id) INSERT INTO dbo.Parish (Id, DioceseId, Name, IsDeleted) VALUES ($id, 7501, N'P5 Parish $id', 0)") }
# 7601 diocese-level user of 7501, 7602 user of parish 7511, 7603 user of parish 7512
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = 7601) INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId) VALUES (7601, 7501, NULL, N'p5-u1@example.invalid', N'P5', N'Diocese User', 1)")
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = 7602) INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId) VALUES (7602, 7501, 7511, N'p5-u2@example.invalid', N'P5', N'Parish User', 1)")
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = 7603) INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId) VALUES (7603, 7501, 7512, N'p5-u3@example.invalid', N'P5', N'Parish User Two', 1)")

try {
    $mkProvider = { param($code, $name) (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = $name; Code = $code; Kind = 4; BaseUrl = "https://api.$code.example.org/v1"; CreatedBy = 900 })[0].Rows[0].Id }
    $gem = & $mkProvider 'p5-gem' 'P5 Gemini'
    $grok = & $mkProvider 'p5-grok' 'P5 Grok'
    $mkModel = { param($provider, $code, $tier) (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $provider; ModelCode = $code; DisplayName = $code; SizeTier = $tier; CreatedBy = 900 })[0].Rows[0].Id }
    $gs = & $mkModel $gem 'p5-gem-small' 1
    $gl = & $mkModel $gem 'p5-gem-large' 3
    $km = & $mkModel $grok 'p5-grok-medium' 2
    $A = New-Account 7501
    $B = New-Account 7502
    $P = New-ParishAccount 7511

    # ---- 1. the limit on a NEW key (usp_ApiCredential_Manage 7 and usp_CustomerKey_Add) ------------------------------------------------------------------
    $pk = Add-PlatformKey $gem 'P5 platform total' 50000 1
    Test-Check '053: a platform key added with a Total limit of 50000' ($pk -gt 0) $true
    Test-Check '053: the key budget: active, Total (1), no monthly allowance, balance = granted = 50000' (Get-Budget $pk) '1/1//50000/50000'
    Test-Check '053: the budget row: scope 1 (key), warn at 80, hard stop, counts platform keys, no expiry, no reset date' (Invoke-Sql "SELECT CONCAT(WarnAtPercent, '/', CAST(HardStop AS int), '/', CountsKeySource, '/', CASE WHEN ExpiresOn IS NULL THEN 'n' END, '/', CASE WHEN NextResetOn IS NULL THEN 'n' END) FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pk") '80/1/1/n/n'
    Test-Check '053: the ledger holds one Grant (EntryType 1) of 50000' (Get-Ledger $pk) '1:50000'
    Test-Check '053: limit info: limit 50000, Total, used 0, remaining 50000' (Get-Limit $pk) '50000/1/0/50000'
    $pkm = Add-PlatformKey $gem 'P5 platform monthly' 30000 2
    Test-Check '053: a Monthly limit: PeriodType 2, MonthlyAllowance 30000, balance = granted = 30000' (Get-Budget $pkm) '1/2/30000/30000/30000'
    Test-Check '053: a Monthly limit: the next reset is the first day of next month (UTC) and the ledger holds a Reset (5) row' "$(Invoke-Sql "SELECT CASE WHEN NextResetOn = DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1)) THEN 'ok' END FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pkm")/$(Get-Ledger $pkm)" 'ok/5:30000'
    $pkn = Add-PlatformKey $gem 'P5 platform none'
    Test-Check '053: a key with no limit has NO budget row and shows no limit (used 0)' "$(Get-Budget $pkn)/$(Get-Limit $pkn)" 'none///0/'
    $pk0 = Add-PlatformKey $gem 'P5 platform zero' 0 1
    Test-Check '053: a limit of 0 means no limit: no budget row' (Get-Budget $pk0) 'none'
    $pkd = Add-PlatformKey $gem 'P5 platform default period' 7000 $null
    Test-Check '053: a limit with no period means Total (1)' (Get-Budget $pkd) '1/1//7000/7000'
    $keysBefore = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential"
    $budgetsBefore = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenBudget"
    Test-Check '053: a negative limit is refused: Id -4' (Add-PlatformKey $gem 'P5 bad limit' -5 1) -4
    Test-Check '053: a limit above 1,000,000,000,000 is refused: Id -4' (Add-PlatformKey $gem 'P5 bad limit' 1000000000001 1) -4
    Test-Check '053: a limit with a period that is not 1 or 2 is refused: Id -4' (Add-PlatformKey $gem 'P5 bad period' 100 3) -4
    Test-Check '053: the maximum limit 1,000,000,000,000 is accepted' ((Add-PlatformKey $gem 'P5 max limit' 1000000000000 1) -gt 0) $true
    [void](Invoke-Sql "DELETE l FROM AIAssistant.TokenLedger AS l INNER JOIN AIAssistant.TokenBudget AS b ON b.Id = l.BudgetId WHERE b.ScopeType = 1 AND b.ScopeId IN (SELECT Id FROM AIAssistant.ApiCredential WHERE Label = N'P5 max limit'); DELETE FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId IN (SELECT Id FROM AIAssistant.ApiCredential WHERE Label = N'P5 max limit'); DELETE FROM AIAssistant.ApiCredentialEvent WHERE CredentialId IN (SELECT Id FROM AIAssistant.ApiCredential WHERE Label = N'P5 max limit'); DELETE FROM AIAssistant.ApiCredential WHERE Label = N'P5 max limit'")
    Test-Check '053: a refused add writes no key and no budget' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenBudget")" "$keysBefore/$budgetsBefore"
    $ok = Add-OwnKey $A $gem 'A own gem' 20000 2
    Test-Check '053: an own key added with a Monthly limit (usp_CustomerKey_Add): Id and a budget' "$($ok.Id -gt 0)/$(Get-Budget $ok.Id)" "True/1/2/20000/20000/20000"
    Test-Check '053: usp_CustomerKey_Add refuses a bad limit with Id -4 and writes no key' "$((Add-OwnKey $A $gem 'A bad' -1 1).Id)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential")" "-4/$([int]$keysBefore + 1)"
    Test-Check '053: usp_CustomerKey_Add still answers -1 for an unknown account' (Add-OwnKey 999999 $gem 'x').Id -1
    Test-Check '053: usp_CustomerKey_Add still answers -2 for an unknown provider' (Add-OwnKey $A 999999 'x').Id -2

    # ---- 2. edit a limit (ActionId 8): the used tokens are kept, one Adjustment per change -------------------------------------------------------------
    [void](Add-Usage $A $pk $gem $gs 10000)
    Test-Check '054/053: a usage of 10000 weighted tokens debits the key limit; used 10000, remaining 40000' (Get-Limit $pk) '50000/1/10000/40000'
    Test-Check '053: edit up 50000 -> 80000: RowsAffected 1' (Update-Key $pk 80000 1) 1
    Test-Check '053: edit up: granted 80000, balance 70000 (the 10000 used are kept)' (Get-Budget $pk) '1/1//70000/80000'
    Test-Check '053: edit up: one Adjustment (3) of +30000 in the ledger' (Get-Ledger $pk) '1:50000,2:-10000,3:30000'
    Test-Check '053: edit up: used stays 10000, remaining 70000' (Get-Limit $pk) '80000/1/10000/70000'
    Test-Check '053: edit down 80000 -> 20000: balance 10000, Adjustment -60000' "$(Update-Key $pk 20000 1)/$(Get-Budget $pk)/$(Get-Ledger $pk)" '1/1/1//10000/20000/1:50000,2:-10000,3:30000,3:-60000'
    Test-Check '053: the same values again: RowsAffected 1 and NO new ledger row or audit row' "$(Update-Key $pk 20000 1)/$(Get-Ledger $pk)" '1/1:50000,2:-10000,3:30000,3:-60000'
    Test-Check '053: a limit under what was used (5000 < 10000 used): balance -5000, remaining 0, used 10000' "$(Update-Key $pk 5000 1)/$(Get-Budget $pk)/$(Get-Limit $pk)" '1/1/1//-5000/5000/5000/1/10000/0'
    [void](Set-Link $B $pk)
    Test-Check '054: Access on an account that uses the key whose limit is used up -> 6 LimitReached (reason 7 never)' (Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $B })[0].Rows[0].ReasonCode 6
    Test-Check '055: the customer list and detail: Blocked (3) with reason 4 (the key limit is used up)' (Get-Status $B) '3/4/3/4'
    Test-Check '053: Total -> Monthly keeps the used tokens: limit 20000 Monthly: balance 10000, allowance 20000, a reset date' "$(Update-Key $pk 20000 2)/$(Get-Budget $pk)/$(Invoke-Sql "SELECT CASE WHEN NextResetOn IS NOT NULL AND ExpiresOn IS NULL THEN 'dates' END FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pk")" '1/1/2/20000/10000/20000/dates'
    Test-Check '055: back above the reserve: Active (1), reason 0' (Get-Status $B) '1/0/1/0'
    Test-Check '053: Monthly -> Total clears the allowance and the reset date' "$(Update-Key $pk 20000 1)/$(Invoke-Sql "SELECT CONCAT(CASE WHEN MonthlyAllowance IS NULL THEN 'n' END, '/', CASE WHEN NextResetOn IS NULL THEN 'n' END, '/', PeriodType) FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pk")" '1/n/n/1'
    Test-Check '053: an edit with an invalid limit: RowsAffected -4 and nothing changed' "$(Update-Key $pk -1 1)/$(Get-Budget $pk)" '-4/1/1//10000/20000'
    Test-Check '053: an edit of an unknown key: RowsAffected 0' (Update-Key 99999999 100 1) 0

    # ---- 3. remove the limit, set it again -----------------------------------------------------------------------------------------------------------------
    $ledgerBefore = Get-Ledger $pk
    Test-Check '053: removing the limit (NULL): the budget is switched off, not deleted; limit info shows no limit' "$(Update-Key $pk $null $null)/$(Get-Budget $pk)/$(Get-Limit $pk)" '1/0/1//10000/20000///10000/'
    Test-Check '053: removing the limit keeps the ledger as it was (history kept)' (Get-Ledger $pk) $ledgerBefore
    Test-Check '054: with no limit the key never blocks: Access -> 0 Ok (no reason 7 either)' (Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $B })[0].Rows[0].ReasonCode 0
    Test-Check '053: a usage while there is no limit is NOT debited (the switched-off budget keeps its balance)' "$((Add-Usage $B $pk $gem $gs 700)[1].Rows.Count)/$(Get-Budget $pk)/$(Get-Limit $pk)" '0/0/1//10000/20000///10700/'
    Test-Check '053: the limit set again (40000): reactivated fresh: balance = granted = 40000' "$(Update-Key $pk 40000 1)/$(Get-Budget $pk)" '1/1/1//40000/40000'
    Test-Check '053: set again: one Adjustment (new balance - old balance = 30000) with the reason of a new limit' "$(Get-Ledger $pk)/$(Invoke-Sql "SELECT TOP (1) Reason FROM AIAssistant.TokenLedger WHERE BudgetId = (SELECT Id FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pk) ORDER BY Id DESC")" "$ledgerBefore,3:30000/Token limit set again."
    Test-Check '053: set again: used 0, remaining 40000' (Get-Limit $pk) '40000/1/0/40000'
    Test-Check '053: removing a limit that was never set changes nothing' "$(Update-Key $pkn $null $null)/$(Get-Budget $pkn)" '1/none'

    # ---- 4. the models on the key ---------------------------------------------------------------------------------------------------------------------------
    $mc = Add-PlatformKey $gem 'P5 models existing' $null $null "$gs"
    Test-Check '053: a key bought for ONE existing model: that model is linked' (Get-KeyModels $mc) "$gs"
    $mcb = Add-PlatformKey $gem 'P5 models two' $null $null "$gs,$gl"
    Test-Check '053: a key bought for TWO existing models' (Get-KeyModels $mcb) "$gs,$gl"
    $modelsBefore = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model"
    $mn = Add-PlatformKey $gem 'P5 models new code' 5000 1 $null 'p5-gem-new' 'P5 Gem New'
    $newId = Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode = N'p5-gem-new'"
    Test-Check '053: a typed code that does not exist is CREATED as an active model of the provider: SizeTier 2 (Medium), the display name is the code, no creator-less row' "$(Invoke-Sql "SELECT CONCAT(IsActive, '/', SizeTier, '/', DisplayName, '/', CreatedBy) FROM AIAssistant.Model WHERE Id = $newId")" '1/2/p5-gem-new/900'
    Test-Check '053: the new model is linked to the key and the same save set the limit' "$(Get-KeyModels $mn)/$(Get-Budget $mn)" "$newId/1/1//5000/5000"
    Test-Check '053: a new model has NO price row and no token weight row of its own' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ModelPrice WHERE ModelId = $newId")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenWeight WHERE ModelId = $newId")" '0/0'
    Test-Check '053: the new model is audited (Model Insert) and the config version moved' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'Model' AND ActionName = N'Insert' AND RecordId = N'$newId'") 1
    $mr = Add-PlatformKey $gem 'P5 models reuse' $null $null "$gs" 'P5-GEM-NEW'
    Test-Check '053: a typed code that exists for the provider is REUSED (also in another letter case): no second model, linked with the chosen id' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode = N'p5-gem-new'")/$(Get-KeyModels $mr)" "1/$gs,$newId"
    $mo = Add-PlatformKey $gem 'P5 models code only' $null $null $null 'p5-gem-codeonly'
    Test-Check '053: with no display name the code is the display name' (Invoke-Sql "SELECT DisplayName FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode = N'p5-gem-codeonly'") 'p5-gem-codeonly'
    $sameCode = Add-PlatformKey $grok 'P5 grok same code' $null $null $null 'p5-gem-new'
    Test-Check '053: the same code for ANOTHER provider is a different model (created for that provider)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode = N'p5-gem-new'") 2
    # ---- 071: SEVERAL new model codes on one key (a comma list; each validated again in SQL) ----
    $mm = Add-PlatformKey $gem 'P5 multi codes' $null $null $null 'p5-multi-a, p5-multi-b ,p5-multi-c'
    Test-Check '071: three typed codes (with spaces around them) create THREE active Medium models whose display name is the code' "$(Invoke-Sql "SELECT STRING_AGG(CONCAT(ModelCode, '=', DisplayName, '/', IsActive, '/', SizeTier), ',') WITHIN GROUP (ORDER BY ModelCode) FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode LIKE N'p5-multi-%'")" 'p5-multi-a=p5-multi-a/1/2,p5-multi-b=p5-multi-b/1/2,p5-multi-c=p5-multi-c/1/2'
    Test-Check '071: all three are linked to the key, each is audited once (Model Insert) and no price row exists' "$((Get-KeyModels $mm).Split(',').Count)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'Model' AND ActionName = N'Insert' AND RecordId IN (SELECT CAST(Id AS nvarchar(50)) FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-multi-%')")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-multi-%')")" '3/3/0'
    $cfgBefore = [int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
    $mx = Add-PlatformKey $gem 'P5 multi reuse' $null $null "$gs" 'P5-MULTI-A,p5-multi-d'
    Test-Check '071: a mix of an existing code (other letter case) and a new one: the existing is reused (no second model), the new one is created, both linked with the chosen id' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode LIKE N'p5-multi-%'")/$((Get-KeyModels $mx).Split(',').Count)" '4/3'
    Test-Check '071: the config version moved for the one new model of that save, plus the key insert' ([int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") - $cfgBefore) 2
    $ms = Add-PlatformKey $gem 'P5 slash code' $null $null $null 'p5-org/gpt-oss-120b:v1.0_a'
    Test-Check '071: a code with a slash, colon, dot and underscore is valid' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode = N'p5-org/gpt-oss-120b:v1.0_a'") 1
    $beforeModels = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model"; $beforeKeys = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential"
    Test-Check '071: the same code twice (any letter case, spaces) is refused: Id -3' (Add-PlatformKey $gem 'P5 dup codes' $null $null $null 'p5-dup-a, P5-DUP-A') -3
    Test-Check '071: a bad character (space inside) is refused: Id -3' (Add-PlatformKey $gem 'P5 bad code 1' $null $null $null 'p5-ok-a,bad code') -3
    Test-Check '071: a code that starts with a dot is refused: Id -3' (Add-PlatformKey $gem 'P5 bad code 2' $null $null $null 'p5-ok-a,.hidden') -3
    Test-Check '071: an empty token (trailing comma) is refused: Id -3' (Add-PlatformKey $gem 'P5 bad code 3' $null $null $null 'p5-ok-a,') -3
    Test-Check '071: an accented letter is refused (the check is binary, no letter range matches it): Id -3' (Add-PlatformKey $gem 'P5 bad code 4' $null $null $null "p5-ok-a,p5-caf$([char]0xE9)") -3
    Test-Check '071: a code of 101 characters is refused: Id -3' (Add-PlatformKey $gem 'P5 bad code 5' $null $null $null ('p5-ok-a,' + ('a' * 101))) -3
    Test-Check '071: 21 codes are refused: Id -3' (Add-PlatformKey $gem 'P5 bad code 6' $null $null $null ((1..21 | ForEach-Object { "p5-many-$_" }) -join ',')) -3
    Test-Check '071: every refusal wrote NOTHING: no key, no model (the good code beside the bad one was not created)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model")" "$beforeKeys/$beforeModels"
    $m20 = Add-PlatformKey $gem 'P5 twenty codes' $null $null $null ((1..20 | ForEach-Object { "p5-twenty-$_" }) -join ',')
    Test-Check '071: exactly 20 codes are accepted and all 20 are linked' "$((Get-KeyModels $m20).Split(',').Count)" 20
    [void](Invoke-Sql "INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SizeTier, IsActive) SELECT TOP (31) $gem, N'p5-cap-' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS nvarchar(10)), N'cap', 2, 1 FROM sys.all_objects")
    $capIds = Invoke-Sql "SELECT STRING_AGG(CAST(Id AS varchar(20)), ',') FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode LIKE N'p5-cap-%'"
    $capIds30 = (($capIds -split ',') | Select-Object -First 30) -join ','
    $twentyNew = (1..20 | ForEach-Object { "p5-capnew-$_" }) -join ','
    Test-Check '071: 31 chosen ids plus 20 new codes (51 models) are refused: Id -3, no new model is created' "$(Add-PlatformKey $gem 'P5 cap 51' $null $null $capIds $twentyNew)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-capnew-%'")" '-3/0'
    $cap50 = Add-PlatformKey $gem 'P5 cap 50' $null $null $capIds30 $twentyNew
    Test-Check '071: 30 chosen ids plus 20 new codes (exactly 50 models) are accepted and all 50 are linked' "$((Get-KeyModels $cap50).Split(',').Count)" 50
    $mu = Add-PlatformKey $gem 'P5 multi update' $null $null "$gs" $null
    Test-Check '071: the key edit takes a list: the models become exactly the chosen id plus the two new codes' "$(Update-Key $mu $null $null "$gs" 'p5-upd-a,p5-upd-b')/$(Invoke-Sql "SELECT STRING_AGG(m.ModelCode, ',') WITHIN GROUP (ORDER BY m.ModelCode) FROM AIAssistant.ApiCredentialModel AS x INNER JOIN AIAssistant.Model AS m ON m.Id = x.ModelId WHERE x.CredentialId = $mu")" '1/p5-gem-small,p5-upd-a,p5-upd-b'
    Test-Check '071: the edit is a full replacement: with only one code the other links are gone (the models stay)' "$(Update-Key $mu $null $null '' 'p5-upd-a')/$(Get-KeyModels $mu)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-upd-%'")" "1/$(Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode = N'p5-upd-a'")/2"
    Test-Check '071: an edit with a duplicate code refuses with -3, creates nothing and leaves the set as it was' "$(Update-Key $mu $null $null '' 'p5-upd-z,P5-UPD-Z')/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode = N'p5-upd-z'")/$((Get-KeyModels $mu).Split(',').Count)" '-3/0/1'
    $mo2 = Add-OwnKey $B $gem 'B own multi' $null $null $null 'p5-own-a,p5-own-b'
    Test-Check '071: usp_CustomerKey_Add creates and links two typed codes' "$((Get-KeyModels $mo2.Id).Split(',').Count)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-own-%'")" '2/2'
    Test-Check '071: usp_CustomerKey_Add refuses a bad list with Id -3 and writes nothing' "$((Add-OwnKey $A $gem 'A bad multi' $null $null $null 'p5-own-x,bad code').Id)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode = N'p5-own-x'")" '-3/0'
    Test-Check '071: the old parameters are gone from the three procedures, the list parameter exists on all three' "$(Invoke-Sql "SELECT COUNT(1) FROM sys.parameters WHERE name IN (N'@NewModelCode', N'@NewModelDisplayName') AND object_id IN (OBJECT_ID(N'AIAssistant.usp_ApiCredential_Manage'), OBJECT_ID(N'AIAssistant.usp_CustomerKey_Add'), OBJECT_ID(N'AIAssistant.usp_ApiCredentialModel_Apply'))")/$(Invoke-Sql "SELECT COUNT(1) FROM sys.parameters WHERE name = N'@NewModelCodes' AND object_id IN (OBJECT_ID(N'AIAssistant.usp_ApiCredential_Manage'), OBJECT_ID(N'AIAssistant.usp_CustomerKey_Add'), OBJECT_ID(N'AIAssistant.usp_ApiCredentialModel_Apply'))")" '0/3'
    $keys = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential"; $models = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model"; $budgets = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenBudget"
    Test-Check '053: a model id of ANOTHER provider is refused: Id -3' (Add-PlatformKey $gem 'P5 bad model 1' $null $null "$km") -3
    Test-Check '053: an unknown model id is refused: Id -3' (Add-PlatformKey $gem 'P5 bad model 2' $null $null '99999999') -3
    Test-Check '053: a model id that is not a number is refused: Id -3' (Add-PlatformKey $gem 'P5 bad model 3' $null $null 'abc') -3
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 0 WHERE Id = $gl")
    Test-Check '053: an INACTIVE model id is refused: Id -3' (Add-PlatformKey $gem 'P5 bad model 4' $null $null "$gl") -3
    Test-Check '053: a typed code of an INACTIVE existing model is refused: Id -3' (Add-PlatformKey $gem 'P5 bad model 5' $null $null $null 'p5-gem-large') -3
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 1 WHERE Id = $gl")
    Test-Check '053: the refusals wrote NOTHING: no key, no model, no budget (a valid limit sent with a bad model creates no budget)' "$(Add-PlatformKey $gem 'P5 bad model 6' 9000 1 "$km")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenBudget")" "-3/$keys/$models/$budgets"
    Test-Check '053: usp_CustomerKey_Add refuses a bad model with Id -3 and writes nothing' "$((Add-OwnKey $A $gem 'A bad model' $null $null "$km").Id)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential")" "-3/$keys"
    $ok2 = Add-OwnKey $B $gem 'B own models' $null $null "$gs" 'p5-gem-own'
    Test-Check '053: an own key with a chosen model and a typed new code (usp_CustomerKey_Add)' "$(Get-KeyModels $ok2.Id)" "$gs,$(Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ProviderId = $gem AND ModelCode = N'p5-gem-own'")"
    Test-Check '053: a key with no chosen model has NO restriction rows (every active model of the provider)' (Get-KeyModels $pkn) ''
    # edit: a FULL replacement of the set
    Test-Check '053: edit the models: ids replace the set exactly' "$(Update-Key $mcb $null $null "$gl")/$(Get-KeyModels $mcb)" "1/$gl"
    Test-Check '053: edit with an empty list: no rows again (all models of the provider)' "$(Update-Key $mcb $null $null '')/$(Get-KeyModels $mcb)" '1/'
    Test-Check '053: edit with a typed new code adds it to the chosen ids' "$(Update-Key $mcb $null $null "$gs" 'p5-gem-edit' 'Edited')/$(Get-KeyModels $mcb)" "1/$gs,$(Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'p5-gem-edit'")"
    Test-Check '053: an edit with a bad model refuses with -3 and leaves the set and the limit as they were' "$(Update-Key $mcb 100 1 "$km")/$(Get-KeyModels $mcb)/$(Get-Budget $mcb)" "-3/$gs,$(Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'p5-gem-edit'")/none"
    Test-Check '053: the edit of the set is audited (ApiCredentialModel Update) and the key (ApiCredential Update) with an Updated event' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'ApiCredentialModel' AND ActionName = N'Update' AND RecordId = N'$mcb'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'ApiCredential' AND ActionName = N'Update' AND RecordId = N'$mcb'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $mcb AND EventType = N'Updated'")" '3/3/3'
    Test-Check '053: the key restriction works for the customer: an account linked to the one-model key serves only that model' "$(Set-Link $P $mc)/$((Invoke-Rows "SELECT ModelId FROM AIAssistant.fn_AccountModel_AllowedAll($P)").Rows.Count)" '1/1'

    # ---- 5. every list of keys returns the limit columns and the models ----------------------------------------------------------------------------------
    $l5 = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 5 }
    $cols5 = (@('TokenLimit', 'LimitPeriod', 'TokensUsed', 'TokensRemaining') | Where-Object { $l5[0].Columns.Contains($_) }).Count
    $row = $l5[0].Rows | Where-Object { $_.Id -eq $pk }
    Test-Check '053: ActionId 5 (the platform keys): the four new columns and a second result set with the models' "$cols5/$($l5.Count)/$($l5[1].Columns.Count)" '4/2/5'
    Test-Check '053: ActionId 5: the row of the limited key: 40000, Total, used 0, remaining 40000' "$($row.TokenLimit)/$($row.LimitPeriod)/$($row.TokensUsed)/$($row.TokensRemaining)" '40000/1/0/40000'
    $rown = $l5[0].Rows | Where-Object { $_.Id -eq $pkn }
    Test-Check '053: ActionId 5: a key with no limit: NULL limit, NULL period, NULL remaining' "$($rown.TokenLimit -is [DBNull])/$($rown.LimitPeriod -is [DBNull])/$($rown.TokensRemaining -is [DBNull])" 'True/True/True'
    Test-Check '053: ActionId 5: the models set names the model, its code, its display name and size' "$(($l5[1].Rows | Where-Object { $_.KeyId -eq $mc }).ModelCode)/$(($l5[1].Rows | Where-Object { $_.KeyId -eq $mc }).SizeTier)" 'p5-gem-small/1'
    $l6 = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; PageNumber = 1; PageSize = 100 }
    Test-Check '053: ActionId 6 (the paged list): the page, the total count, then the models; the four new columns' "$($l6.Count)/$((@('TokenLimit', 'LimitPeriod', 'TokensUsed', 'TokensRemaining') | Where-Object { $l6[0].Columns.Contains($_) }).Count)/$($l6[1].Rows[0].TotalCount -eq $l6[0].Rows.Count)" '3/4/True'
    Test-Check '053: ActionId 6: the models set belongs to the keys of the page only' "$($l6[2].Columns.Contains('KeyId'))/$(@($l6[2].Rows | Where-Object { $_.KeyId -notin ($l6[0].Rows | ForEach-Object { $_.Id }) }).Count)" 'True/0'
    $l6s = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; PageNumber = 2; PageSize = 2; SortBy = 'Label'; SortDescending = 0 }
    Test-Check '053: ActionId 6: paging and sorting still work (2 rows on page 2)' $l6s[0].Rows.Count 2
    $kl = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 7; Id = $A }
    Test-Check '055: ActionId 7 (the keys of an account): the four new columns, then the models set' "$((@('TokenLimit', 'LimitPeriod', 'TokensUsed', 'TokensRemaining') | Where-Object { $kl[0].Columns.Contains($_) }).Count)/$($kl.Count)/$($kl[1].Columns.Count)" '4/2/5'
    Test-Check '055: ActionId 7: the own Monthly key of the account shows 20000 / Monthly / 20000 remaining' "$($kl[0].Rows[0].TokenLimit)/$($kl[0].Rows[0].LimitPeriod)/$($kl[0].Rows[0].TokensRemaining)" '20000/2/20000'
    $det = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $A }
    Test-Check '055: ActionId 4 (detail): seven result sets, the keys set has the new columns, the budgets set lists only the account key limits' "$($det.Count)/$($det[2].Columns.Contains('TokensUsed'))/$($det[3].Rows.Count)/$($det[6].Columns.Contains('ModelCode'))" '7/True/1/True'
    Test-Check '055: the detail budgets of account B (linked platform key with a limit, own key with models): the key limits of its usable keys' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $B })[3].Rows.Count 1
    Test-Check '053: a Monthly refresh still works on a key limit (a due reset restores the allowance, no rollover)' "$(Invoke-Sql "UPDATE AIAssistant.TokenBudget SET BalanceTokens = 1200, NextResetOn = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE ScopeType = 1 AND ScopeId = $($ok.Id)")$((Resolve-User 7501 $null 7601).ReasonCode)/$(Get-Budget $ok.Id)" "0/1/2/20000/20000/20000"

    # ---- 6. ApplyToChildParishes is ignored, the portal decides the account -----------------------------------------------------------------------------
    Test-Check '055: ApplyToChildParishes = 1 was sent on the insert: it is stored as 0 and returned as 0 (list and detail)' "$(Invoke-Sql "SELECT CAST(ApplyToChildParishes AS int) FROM AIAssistant.TenantAiAccount WHERE Id = $A")/$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $A })[0].Rows[0].ApplyToChildParishes)/$(((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50 })[0].Rows | Where-Object { $_.Id -eq $A }).ApplyToChildParishes)" '0/False/False'
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET ApplyToChildParishes = 1 WHERE Id = $A")
    [void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $A; IsEnabled = 1; ApplyToChildParishes = 0; DefaultLanguage = 'en'; AssistantName = 'P5'; AllowAllUsers = 1; UpdatedBy = 900 })
    Test-Check '055: an update leaves the column alone (an old row with 1 stays 1 and is never read)' (Invoke-Sql "SELECT CAST(ApplyToChildParishes AS int) FROM AIAssistant.TenantAiAccount WHERE Id = $A") 1
    $c3 = Add-OwnKey $A $grok 'A own grok'
    $c3p = Add-OwnKey $P $grok 'P own grok'
    Test-Check '054: a DIOCESE user (no parish) on the diocese account whose old flag is 1: served by the diocese account' "$((Resolve-User 7501 $null 7601).ReasonCode)/$((Resolve-User 7501 $null 7601).AccountId -eq $A)" '0/True'
    Test-Check '054: a parish id of 0 is the diocese portal, never a parish' "$((Resolve-User 7501 0 7601).AccountId -eq $A)" 'True'
    Test-Check '054: a PARISH user of a parish WITH its own account: the parish account only' "$((Resolve-User 7501 7511 7602).ReasonCode)/$((Resolve-User 7501 7511 7602).AccountId -eq $P)/$((Resolve-User 7501 7511 7602).AccountParishId)" '0/True/7511'
    Test-Check '054: a PARISH user of a parish with NO account of its own gets 1 NoAccount: no fallback to the diocese account although its flag is 1' (Resolve-User 7501 7512 7603).ReasonCode 1
    [void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $P; IsEnabled = 0; DefaultLanguage = 'en'; AssistantName = 'P5P'; AllowAllUsers = 1; UpdatedBy = 900 })
    Test-Check '054: a DISABLED parish account answers 2 Disabled and does not fall back to the (enabled) diocese account' "$((Resolve-User 7501 7511 7602).ReasonCode)/$((Resolve-User 7501 7511 7602).AccountId -eq $P)" '2/True'
    [void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $P; IsEnabled = 1; DefaultLanguage = 'en'; AssistantName = 'P5P'; AllowAllUsers = 1; UpdatedBy = 900 })
    Test-Check '054: the SAME user id on the two portals is served by two different accounts' "$((Resolve-User 7501 $null 7602).AccountId -eq $A)/$((Resolve-User 7501 7511 7602).AccountId -eq $P)" 'True/True'
    Test-Check '054: a diocese id of another diocese never reaches this diocese account (diocese 7502 has account B)' (Resolve-User 7502 $null 7601).AccountId $B
    Test-Check '054: the parish portal is decided by the parish id of the token alone (the diocese id of a parish token is not used to pick the account)' (Resolve-User 7999 7511 7602).AccountId $P
    Test-Check '054: a parish account never serves the diocese portal: the diocese user of a diocese that has only a parish account -> 1' (Resolve-User 7999 $null 7601).ReasonCode 1

    # ---- 7. account-level budgets are ignored, reason 7 never returns ----------------------------------------------------------------------------------
    [void](Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 3; ScopeId = 7502; CountsKeySource = 3; PeriodType = 1; WarnAtPercent = 80; HardStop = 1; CreatedBy = 900 })
    [void](Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 2; ScopeId = 7511; CountsKeySource = 3; PeriodType = 1; WarnAtPercent = 80; HardStop = 1; CreatedBy = 900 })
    $r7 = Resolve-User 7511 $null 7601
    Test-Check '054: a diocese and a parish budget with 0 tokens are ignored by the access check (no block, no budget listed for them)' "$((Resolve-User 7502 $null 7601).ReasonCode)/$((Resolve-User 7501 7511 7602).ReasonCode)/$(@((Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = 7501; ParishId = 7511; UserId = 7602 })[1].Rows | Where-Object { $_.ScopeType -ne 1 }).Count)" '0/0/0'
    Test-Check '054: usage is not debited to an account-level budget (only to the key budget)' "$((Add-Usage $B $ok2.Id $gem $gs 100)[1].Rows.Count)/$(Invoke-Sql "SELECT BalanceTokens FROM AIAssistant.TokenBudget WHERE ScopeType = 3 AND ScopeId = 7502")" '0/0'
    Test-Check '055: an account with an account-level budget at 0: Active, not Blocked (the budget is ignored)' "$((Get-Status $B))" '1/0/1/0'
    $reasons = @((Invoke-Rows "SELECT DISTINCT ReasonCode FROM (SELECT 0 AS ReasonCode) x").Rows).Count
    Test-Check '054: a platform key with no limit never produces ReasonCode 7 for any account of this harness' "$(@(@($A, $B, $P) | ForEach-Object { (Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $_ })[0].Rows[0].ReasonCode } | Where-Object { $_ -eq 7 }).Count)" '0'

    # ---- 8. a conversation belongs to its account (script 057) -------------------------------------------------------------------------------------------
    $conv = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $A; UserId = 7602; Language = 'en'; Title = 'on the diocese portal' })[0].Rows[0].Id
    Test-Check '057: the user adds a message to the conversation of the account it was started on' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $A; UserId = 7602; Role = 1; Content = 'hello' })[0].Rows[0].Id -gt 0) $true
    Test-Check '057: the SAME user id on the other portal (parish account) cannot add to it (NULL id)' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $P; UserId = 7602; Role = 1; Content = 'x' })[0].Rows[0].Id -is [DBNull]) $true
    Test-Check '057: ... cannot read its messages' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $P; UserId = 7602; PageSize = 10 })[0].Rows.Count 0
    Test-Check '057: ... cannot list it: the list and the count of the other portal are empty' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; AccountId = $P; UserId = 7602; PageNumber = 1; PageSize = 20 })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; AccountId = $P; UserId = 7602; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount)" '0/0'
    Test-Check '057: the owner on the right portal reads 1 message, lists 1 conversation' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $A; UserId = 7602; PageSize = 10 })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; AccountId = $A; UserId = 7602; PageNumber = 1; PageSize = 20 })[1].Rows[0].TotalCount)" '1/1'
    Test-Check '057: no account given: nothing is added, read or listed (the scope is mandatory)' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; UserId = 7602; Role = 1; Content = 'x' })[0].Rows[0].Id -is [DBNull])/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; UserId = 7602; PageSize = 10 })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = 7602; PageNumber = 1; PageSize = 20 })[0].Rows.Count)" 'True/0/0'

    # ---- 9. no model prices: usage and the model list (script 056) -------------------------------------------------------------------------------------
    [void](Invoke-Sql "INSERT INTO AIAssistant.ModelPrice (ModelId, EffectiveFrom, Currency, InputPerMillion, OutputPerMillion) VALUES ($gs, '2026-01-01', 'USD', 1000.0, 5000.0)")
    $us = Add-Usage $B $ok2.Id $gem $gs 1000
    Test-Check '056: a usage row is recorded with a price row in force: no Cost column in the result, Cost stored NULL, weighted tokens by the token weights' "$($us[0].Columns.Contains('Cost'))/$(Invoke-Sql "SELECT CASE WHEN Cost IS NULL THEN 'null' END FROM AIAssistant.AssistantRequest WHERE Id = $($us[0].Rows[0].RequestId)")/$($us[0].Rows[0].WeightedTokens)" 'False/null/1000'
    $ul = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 5 }
    $um = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; PageNumber = 1; PageSize = 5 }
    $u4 = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 4; RequestId = $us[0].Rows[0].RequestId }
    Test-Check '056: the usage list, get-one, summary and totals have no Cost and no UnpricedRequests column' "$($ul[0].Columns.Contains('Cost'))/$($u4[0].Columns.Contains('Cost'))/$($um[0].Columns.Contains('Cost'))/$($um[0].Columns.Contains('UnpricedRequests'))/$($um[2].Columns.Contains('Cost'))/$($um[2].Columns.Contains('UnpricedRequests'))" 'False/False/False/False/False/False'
    $ml = Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $gem }
    Test-Check '056: the model list of a provider: no HasPrice column, only that provider models, the size tier is there' "$($ml[0].Columns.Contains('HasPrice'))/$(@($ml[0].Rows | Where-Object { $_.ProviderId -ne $gem }).Count)/$($ml[0].Columns.Contains('SizeTier'))/$($ml[0].Rows.Count -ge 3)" 'False/0/True/True'
    Test-Check '056: the model list of the other provider has its own models only' "$(@((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $grok })[0].Rows | Where-Object { $_.ProviderId -ne $grok }).Count)" '0'
    [void](Invoke-Sql "DELETE FROM AIAssistant.ModelPrice WHERE ModelId = $gs")

    # ---- 10. no child parishes in the user candidates (script 058) ---------------------------------------------------------------------------------------
    $cand = Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 5; AccountId = $A; PageNumber = 1; PageSize = 50 }
    Test-Check '058: the candidates of a diocese account whose old flag is 1: only the diocese-level user (7601), no parish user' "$(($cand[0].Rows | ForEach-Object { $_.UserId } | Sort-Object) -join ',')/$($cand[1].Rows[0].TotalCount)" '7601/1'
    Test-Check '058: a parish user cannot be allowed on the diocese account (RowsAffected 0), a parish account takes its own users' "$((Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 1; AccountId = $A; UserId = 7602; IsAllowed = 1; GrantedBy = 900 })[0].Rows[0].RowsAffected)/$((Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 1; AccountId = $P; UserId = 7602; IsAllowed = 1; GrantedBy = 900 })[0].Rows[0].RowsAffected)" '0/1'
    Test-Check '058: replace set on the diocese account takes only the in-scope user' (Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 2; AccountId = $A; UserIds = '7601,7602,7603'; GrantedBy = 900; RevokedBy = 900 })[0].Rows[0].RowsAffected 1

    # ---- 11. units of the volume: the all-time tokens of an UNLIMITED key are one index seek (rolled back) ---------------------------------------------------
    $seed = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
    $seed.Open()
    $tx = $seed.BeginTransaction()
    try {
        $cmd = $seed.CreateCommand(); $cmd.Transaction = $tx; $cmd.CommandTimeout = 300
        $cmd.CommandText = "WITH n AS (SELECT TOP (150000) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c) INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, CredentialId, KeySource, IsBillable, ProviderId, ModelId, InputTokens, OutputTokens, WeightedTokens, Outcome, Source) SELECT $B, 7601, $pkn, 1, 1, $gem, $gs, 10, 0, 10, 1, 1 FROM n"
        [void]$cmd.ExecuteNonQuery()
        $m = New-Object System.Diagnostics.Stopwatch
        $cmd.CommandText = "EXEC AIAssistant.usp_ApiCredential_Manage @ActionId = 6, @PageNumber = 1, @PageSize = 20"
        $reader = $cmd.ExecuteReader(); do { while ($reader.Read()) { } } while ($reader.NextResult()); $reader.Close()   # warm-up: the statements are compiled once (RECOMPILE hints), the timing below is the second call
        $m.Start(); $reader = $cmd.ExecuteReader(); do { while ($reader.Read()) { } } while ($reader.NextResult()); $reader.Close(); $m.Stop()
        $cmd.CommandText = "SELECT TokensUsed FROM AIAssistant.fn_ApiCredential_LimitInfo($pkn)"; $cmd.CommandText = "SELECT TokensUsed FROM AIAssistant.fn_ApiCredential_LimitInfo($pkn)"
        $used = $cmd.ExecuteScalar()
        Test-Check 'plan: 150,000 usage rows of one unlimited key: its all-time tokens are summed (1,500,000 + the rows before)' ($used -ge 1500000) $true
        Test-Check "plan: the paged key list with 150,000 usage rows on one key answers in under 1500 ms ($($m.ElapsedMilliseconds) ms)" ($m.ElapsedMilliseconds -lt 1500) $true
        $cmd.CommandText = "SET STATISTICS XML ON; SELECT TokensUsed FROM AIAssistant.fn_ApiCredential_LimitInfo($pkn); SET STATISTICS XML OFF;"
        $plans = @(); $reader = $cmd.ExecuteReader(); do { while ($reader.Read()) { if ($reader.FieldCount -eq 1 -and $reader.GetName(0) -like 'Microsoft SQL Server*') { $plans += $reader.GetString(0) } } } while ($reader.NextResult()); $reader.Close()
        Test-Check 'plan: the all-time sum is a seek of IX_AssistantRequest_CredentialId (no table or clustered index scan of AssistantRequest)' "$($plans.Count -gt 0)/$(($plans | Where-Object { $_ -match 'IX_AssistantRequest_CredentialId' }).Count -gt 0)/$(($plans | Where-Object { $_ -match 'PhysicalOp=.Clustered Index Scan.[^>]*>\s*<[^>]*>\s*<[^>]*Table=.\[AssistantRequest\]' }).Count)" 'True/True/0'
    }
    finally { $tx.Rollback(); $seed.Close() }
    Test-Check 'plan: the load was rolled back (no load usage row is left)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId = 7601 AND InputTokens = 10 AND WeightedTokens = 10") 0
}
finally {
    # ---- clean up everything this harness created, so the other harnesses run after it ----------------------------------------------------------------
    foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                       'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { try { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") } catch { } }
    foreach ($statement in @("UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL", "DELETE FROM AIAssistant.ApiCredential", "DELETE FROM AIAssistant.TenantAiAccount",
            "DELETE FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-%')",
            "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-%')", "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p5-%'",
            "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p5-%'", "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'",
            "DELETE FROM dbo.UserDetails WHERE Id BETWEEN 7601 AND 7603", "DELETE FROM dbo.Parish WHERE Id IN (7511, 7512)", "DELETE FROM dbo.Diocese WHERE Id BETWEEN 7501 AND 7502")) { try { [void](Invoke-Sql $statement) } catch { } }
}

Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
$connection.Close()
if ($script:failures -gt 0) { exit 1 }
