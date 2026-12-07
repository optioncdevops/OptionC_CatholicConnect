# AIAssistant phase 1: behaviour checks of the stored procedures 007 to 012 against a SCRATCH database.
# Prepare once:  create the database, run db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 012 with sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i <script> (see TEST.md).
# Run:           powershell -NoProfile -File db-test-procedures.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY: the script DELETES every AIAssistant row first, so it refuses any database whose name does not end in "_scratch".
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

# ---- clean start -------------------------------------------------------------------------------------------------------------------------------------
foreach ($table in 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog', 'ModelPrice') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")

# Dioceses 1 (parishes 11, 12) and 2 (parish 21); users 101 diocese admin, 111/112 parish 11, 121 parish 12, 201 diocese 2, 211 parish 21 (db-stub-prerequisites.sql).
function Resolve([int]$d, $p, [int]$u) { $t = Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = $d; ParishId = $p; UserId = $u }; return $t }

# ---- 1. no account -----------------------------------------------------------------------------------------------------------------------------------
Test-Check 'resolve: no account -> 1 NoAccount' (Resolve 1 11 111)[0].Rows[0].ReasonCode 1

# ---- 2. diocese account, covers parishes ------------------------------------------------------------------------------------------------------------
$d1 = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 1; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'es'; KeyMode = 1; CreatedBy = 900;
        DataPolicyVersion = 'v1'; AcceptedByName = 'Fr Test'; AcceptedOn = [datetime]'2026-12-01' })[0].Rows[0].Id
Test-Check 'account insert returns an id' ($d1 -gt 0) $true
Test-Check 'exists check finds the diocese account' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 6; TenantType = 1; DioceseId = 1 })[0].Rows[0].Id $d1
Test-Check 'exists check: other diocese has none' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 6; TenantType = 1; DioceseId = 2 })[0].Rows.Count 0
Test-Check 'a second account for the same diocese is answered with Id -3 inside the procedure' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 1; CreatedBy = 900 })[0].Rows[0].Id -3
Test-Throws 'ActionId 3 (delete) is reserved' { Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 3; Id = $d1 } }
Test-Throws 'unknown ActionId throws' { Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 99 } }
Test-Check 'resolve: user not allowed -> 3' (Resolve 1 11 111)[0].Rows[0].ReasonCode 3

# ---- 3. users: scope, allow, stop ---------------------------------------------------------------------------------------------------------------------
Test-Check 'user 211 (another diocese) cannot be allowed' (Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 211; IsAllowed = 1; GrantedBy = 900 })[0].Rows[0].RowsAffected 0
$cand = Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 5; AccountId = $d1; PageNumber = 1; PageSize = 50 }
Test-Check 'candidates of a covering diocese: 5 users (101,111,112,121 and none of diocese 2)' $cand[0].Rows.Count 4
Test-Check 'candidates total count' $cand[1].Rows[0].TotalCount 4
Test-Check 'replace set allows 111 and 112' (Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 2; AccountId = $d1; UserIds = '111,112,211'; GrantedBy = 900; RevokedBy = 900 })[0].Rows[0].RowsAffected 2
Test-Check 'allowed id count' (Invoke-Proc 'AIAssistant.usp_TenantUser_Manage' @{ ActionId = 4; AccountId = $d1 })[0].Rows.Count 2
Test-Check 'resolve: allowed but no key -> 4 NoKey' (Resolve 1 11 111)[0].Rows[0].ReasonCode 4

# ---- 4. platform key, budgets -------------------------------------------------------------------------------------------------------------------------
$anthropic = Invoke-Sql "SELECT Id FROM AIAssistant.Provider WHERE Code = N'anthropic'"
$platform = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; ProviderId = $anthropic; Source = 1; Label = 'OptionC platform key'; KeyRef = 'AIAssistantProviders:Anthropic:ApiKey'; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'platform key listed' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 5 })[0].Rows.Count 1
[void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $d1; PlatformCredentialId = $platform; KeyMode = 1; UpdatedBy = 900 })
Test-Check 'resolve: platform key without a budget -> 7 NoBudget' (Resolve 1 11 111)[0].Rows[0].ReasonCode 7
$b1 = (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 3; ScopeId = 1; CountsKeySource = 1; PeriodType = 1; WarnAtPercent = 80; HardStop = 1; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'budget with no tokens -> 6 LimitReached' (Resolve 1 11 111)[0].Rows[0].ReasonCode 6
Test-Check 'grant 100000 gives the balance' (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $b1; EntryType = 1; Tokens = 100000; Reference = 'INV-1'; Reason = 'test'; CreatedBy = 900 })[0].Rows[0].BalanceTokens 100000
$r = Resolve 1 11 111
Test-Check 'resolve: parish user of a covering diocese -> 0 Ok' $r[0].Rows[0].ReasonCode 0
Test-Check 'resolve: default model is the setting' $r[0].Rows[0].ModelCode 'claude-haiku-5-5'
Test-Check 'resolve: key source platform' $r[0].Rows[0].KeySource 1
Test-Check 'resolve: account id' $r[0].Rows[0].AccountId $d1
Test-Check 'resolve: one budget listed' $r[1].Rows.Count 1

# ---- 5. usage and weights -------------------------------------------------------------------------------------------------------------------------------
$model = Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-haiku-5-5'"
$u = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; DioceseId = 1; ParishId = 11; CredentialId = $platform; KeySource = 1; ProviderId = $anthropic; ModelId = $model;
        InputTokens = 1000; OutputTokens = 500; CacheReadTokens = 2000; CacheWriteTokens = 0; LatencyMs = 800; Outcome = 1 }
Test-Check 'weighted tokens = 1000 + 500 + 2000 x 0.1' $u[0].Rows[0].WeightedTokens 1700
Test-Check 'cost is NULL without a price row' ($u[0].Rows[0].Cost -is [DBNull]) $true
Test-Check 'one budget debited' $u[1].Rows.Count 1
Test-Check 'balance after usage' $u[1].Rows[0].BalanceTokens 98300
Test-Check 'ledger rows: grant + usage' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenLedger WHERE BudgetId = $b1") 2
Test-Check 'ledger usage row is negative' (Invoke-Sql "SELECT Tokens FROM AIAssistant.TokenLedger WHERE BudgetId = $b1 AND EntryType = 2") -1700
Test-Check 'ledger sum equals the balance counter' (Invoke-Sql "SELECT SUM(Tokens) FROM AIAssistant.TokenLedger WHERE BudgetId = $b1") (Invoke-Sql "SELECT BalanceTokens FROM AIAssistant.TokenBudget WHERE Id = $b1")
[void](Invoke-Sql "INSERT INTO AIAssistant.ModelPrice (ModelId, EffectiveFrom, Currency, InputPerMillion, OutputPerMillion) VALUES ($model, '2026-01-01', 'USD', 1000.0, 5000.0)")
$u2 = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; DioceseId = 1; ParishId = 11; CredentialId = $platform; KeySource = 1; ProviderId = $anthropic; ModelId = $model;
        InputTokens = 1000; OutputTokens = 0; Outcome = 1 }
Test-Check 'cost = 1,000 input tokens x 1000.0 per million' ([decimal]$u2[0].Rows[0].Cost -eq 1) $true
$list = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; AccountId = $d1; PageNumber = 1; PageSize = 1 }
Test-Check 'usage list pages: one row, total 2' ("$($list[0].Rows.Count)/$($list[1].Rows[0].TotalCount)") '1/2'
Test-Check 'ledger page: total 3 rows' (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 5; BudgetId = $b1; PageNumber = 1; PageSize = 2 })[1].Rows[0].TotalCount 3

# ---- 6. the limit blocks, a grant releases -----------------------------------------------------------------------------------------------------------
[void](Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $b1; EntryType = 3; Tokens = -96000; Reason = 'test drain'; CreatedBy = 900 })
Test-Check 'balance below the reserve -> 6 LimitReached' (Resolve 1 11 111)[0].Rows[0].ReasonCode 6
[void](Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $b1; EntryType = 1; Tokens = 50000; Reference = 'INV-2'; CreatedBy = 900 })
Test-Check 'after a new grant the same user works again -> 0' (Resolve 1 11 111)[0].Rows[0].ReasonCode 0
[void](Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $b1; EntryType = 3; Tokens = -40000; Reason = 'test use'; CreatedBy = 900 })
$w = Resolve 1 11 111
Test-Check 'warning: 92 percent used, still allowed' "$($w[0].Rows[0].ReasonCode)/$($w[0].Rows[0].IsWarning)" '0/True'

# ---- 7. parish opt-out, flag off --------------------------------------------------------------------------------------------------------------------------
$p11 = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; DioceseId = 2; ParishId = 11; IsEnabled = 0; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'a parish account takes its diocese from the parish, not from the request (sent 2, stored 1)' (Invoke-Sql "SELECT DioceseId FROM AIAssistant.TenantAiAccount WHERE Id = $p11") 1
Test-Check 'an unknown parish is refused with Id -1' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; ParishId = 999; CreatedBy = 900 })[0].Rows[0].Id -1
Test-Check 'an unknown diocese is refused with Id -1' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 999; CreatedBy = 900 })[0].Rows[0].Id -1
Test-Check 'parish with its own DISABLED row opts out -> 2 Disabled' (Resolve 1 11 111)[0].Rows[0].ReasonCode 2
Test-Check 'another parish of the diocese still inherits (121 not allowed -> 3, not 1)' (Resolve 1 12 121)[0].Rows[0].ReasonCode 3
[void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $d1; IsEnabled = 1; ApplyToChildParishes = 0; PlatformCredentialId = $platform; KeyMode = 1; UpdatedBy = 900 })
Test-Check 'flag 0: parish 12 gets no account -> 1 NoAccount' (Resolve 1 12 121)[0].Rows[0].ReasonCode 1
Test-Check 'flag 0: the diocese-level user 101 is not allowed yet -> 3' (Resolve 1 $null 101)[0].Rows[0].ReasonCode 3

# ---- 8. client key: encrypted value, replace, invalid, fallback ----------------------------------------------------------------------------------------
[void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $d1; IsEnabled = 1; ApplyToChildParishes = 1; KeyMode = 2; PlatformCredentialId = $platform; FallbackToPlatform = 0; AllowAllUsers = 1; UpdatedBy = 900 })
Test-Check 'client key mode with no client key -> 4 NoKey' (Resolve 1 $null 101)[0].Rows[0].ReasonCode 4
$c1 = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; AccountId = $d1; ProviderId = $anthropic; Source = 2; Label = 'Client key'; CipherText = [byte[]](1, 2, 3, 4); MasterKeyId = 'm1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'resolve with an active client key -> 0, key source client' (Resolve 1 $null 101)[0].Rows[0].KeySource 2
$c2 = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; AccountId = $d1; ProviderId = $anthropic; Source = 2; Label = 'Client key 2'; CipherText = [byte[]](5, 6, 7, 8); MasterKeyId = 'm1'; Last4 = 'wxyz'; CreatedBy = 900 })[0].Rows[0].Id
# Security review fixes: a client key of an account can never be chosen as a platform key, and a deleted parish never gets an account.
Test-Check 'insert with a client key as platform key is refused with Id -2' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; ParishId = 21; PlatformCredentialId = $c1; CreatedBy = 900 })[0].Rows[0].Id -2
Test-Check 'update with a client key as platform key is refused with RowsAffected -1' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $d1; PlatformCredentialId = $c1; KeyMode = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected -1
Test-Check 'the refused update changed nothing (platform key still the catalogue key)' (Invoke-Sql "SELECT PlatformCredentialId FROM AIAssistant.TenantAiAccount WHERE Id = $d1") $platform
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = 22) INSERT INTO dbo.Parish (Id, DioceseId, Name, IsDeleted) VALUES (22, 1, N'Closed parish', 1)")
Test-Check 'a deleted parish gets no account even with a valid diocese in the request (Id -1)' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; ParishId = 22; DioceseId = 1; CreatedBy = 900 })[0].Rows[0].Id -1
Test-Check 'the old client key is Disabled when replaced' (Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $c1") 3
Test-Check 'resolve uses the new key' (Resolve 1 $null 101)[0].Rows[0].CredentialId $c2
$getKey = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = $c2 }
Test-Check 'ActionId 4 returns the cipher text to the service' (($getKey[0].Rows[0].CipherText) -join ',') '5,6,7,8'
$keyList = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 5; AccountId = $d1 }
Test-Check 'the key list has no cipher column' ($keyList[0].Columns.Contains('CipherText')) $false
[void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $c2; Status = 2; UpdatedBy = 900; Detail = 'test call failed' })
Test-Check 'invalid client key, no fallback -> 5 KeyInvalid' (Resolve 1 $null 101)[0].Rows[0].ReasonCode 5
[void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $d1; IsEnabled = 1; ApplyToChildParishes = 1; KeyMode = 2; PlatformCredentialId = $platform; FallbackToPlatform = 1; AllowAllUsers = 1; UpdatedBy = 900 })
Test-Check 'invalid client key with FallbackToPlatform -> platform key used' (Resolve 1 $null 101)[0].Rows[0].KeySource 1

# ---- 9. monthly budget refresh ---------------------------------------------------------------------------------------------------------------------------
$m = (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 2; ScopeId = 12; CountsKeySource = 3; PeriodType = 2; MonthlyAllowance = 5000; CreatedBy = 900 })[0].Rows[0].Id
Test-Check 'a new monthly budget starts with its allowance' (Invoke-Sql "SELECT BalanceTokens FROM AIAssistant.TokenBudget WHERE Id = $m") 5000
[void](Invoke-Sql "UPDATE AIAssistant.TokenBudget SET BalanceTokens = 1200, NextResetOn = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE Id = $m")
[void](Resolve 1 $null 101)
Test-Check 'a due monthly budget is reset to the allowance (no rollover)' (Invoke-Sql "SELECT BalanceTokens FROM AIAssistant.TokenBudget WHERE Id = $m") 5000
Test-Check 'the reset wrote an Expire and a Reset ledger row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenLedger WHERE BudgetId = $m AND EntryType IN (4, 5)") 3
Test-Check 'next reset is in the future' (Invoke-Sql "SELECT CASE WHEN NextResetOn > SYSUTCDATETIME() THEN 1 ELSE 0 END FROM AIAssistant.TokenBudget WHERE Id = $m") 1

# ---- 10. chat ---------------------------------------------------------------------------------------------------------------------------------------------------
$conv = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $d1; UserId = 111; Language = 'es'; Title = 'Hola' })[0].Rows[0].Id
Test-Check 'a user adds a message to their own chat' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; UserId = 111; Role = 1; Content = 'Hola' })[0].Rows[0].Id -gt 0) $true
Test-Check 'another user cannot add to it' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; UserId = 112; Role = 1; Content = 'x' })[0].Rows[0].Id -is [DBNull]) $true
Test-Check 'another user cannot read it' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; UserId = 112; PageSize = 10 })[0].Rows.Count 0
Test-Check 'the owner reads it' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; UserId = 111; PageSize = 10 })[0].Rows.Count 1

# ---- 11. audit and secrets --------------------------------------------------------------------------------------------------------------------------------
Test-Check 'config audit has rows' ((Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog") -gt 0) $true
Test-Check 'no audit row contains cipher text' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE AfterJson LIKE N'%CipherText%' OR BeforeJson LIKE N'%CipherText%'") 0
Test-Check 'config version was bumped' ((Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") -gt 1) $true
Test-Check 'account history written' ((Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $d1") -gt 3) $true
$get = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $d1 }
Test-Check 'get account: five result sets' $get.Count 5
Test-Check 'get account: consent kept' $get[1].Rows[0].DataPolicyVersion 'v1'
$accounts = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 10; SortBy = 'TenantName' }
Test-Check 'account list: 2 accounts, total 2' ("$($accounts[0].Rows.Count)/$($accounts[1].Rows[0].TotalCount)") '2/2'

$connection.Close()
Write-Host ""
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
if ($script:failures -gt 0) { exit 1 }
