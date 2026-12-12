# AIAssistant phase 4, MANY KEYS PER CUSTOMER (owner decision 2026-12-08): behaviour checks of scripts 047 to 052 against a SCRATCH database:
#   047 AIAssistant.TenantAiAccountKey and the migration of PlatformCredentialId                 048 fn_AccountKey_Usable and fn_AccountModel_AllowedAll (the usable keys, the allowed models across all keys)
#   049 usp_Access_Resolve and usp_Access_ResolveAccount (the key follows the model, the reasons 4, 5, 8)   050 usp_ApiCredential_Manage ActionId 1 and 2 and usp_CustomerKey_Add (one active own key PER PROVIDER)
#   051 usp_TenantAccount_Manage (ActionId 7 key list, 8 link, 9 switch, the ignored KeyMode columns, the models checked against the keys, the StatusReason in the list and the detail)
#   052 usp_Chat_Manage ActionId 8 (all usable keys, ProviderName) and usp_Model_Manage ActionId 6 (@ProviderIds)      plus the plan checks at 5,000 accounts and 20,000 keys (rolled back).
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 052 with   sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aiassistant_scratch -i <script>   (every script twice).
# Run:           powershell -NoProfile -File db-test-account-keys.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine)
# SAFETY: it refuses any database whose name does not end in "_scratch". It DELETES the AIAssistant account, key and chat rows first (like the other harnesses) and removes every provider, model, account and stub row it created
#         when it ends. All data it invents is fake (ids 7301 and above, provider and model codes starting with p4-). The 5,000 account plan check runs inside a transaction that is ROLLED BACK.
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0
$script:messages = New-Object System.Collections.ArrayList
$connection.add_InfoMessage({ param($sender, $e) [void]$script:messages.Add($e.Message) })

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
function New-Account([int]$diocese) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = $diocese; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'P4'; AllowAllUsers = 1; CreatedBy = 900 })[0].Rows[0].Id }
function Add-OwnKey([int]$account, [int]$provider, [string]$label) { return (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $account; ProviderId = $provider; Label = $label; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0] }
function Add-PlatformKey([int]$provider, [string]$label) { return (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $provider; Label = $label; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'wxyz'; CreatedBy = 900 })[0].Rows[0].Id }
function Set-Link([int]$account, [int]$key) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 8; Id = $account; CredentialId = $key; CreatedBy = 900 })[0].Rows[0].RowsAffected }
function Set-LinkActive([int]$account, [int]$key, [int]$active) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 9; Id = $account; CredentialId = $key; IsActive = $active; UpdatedBy = 900 })[0].Rows[0].RowsAffected }
function Resolve-User([int]$diocese, $requested) { return (Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = $diocese; ParishId = $null; UserId = 7401; RequestedModelId = $requested })[0].Rows[0] }
function Resolve-Account([int]$account) { return (Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $account })[0].Rows[0] }
function Save-Models([int]$account, [string]$ids, $default) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $account; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'P4'; AllowAllUsers = 1; ModelIds = $ids; DefaultModelId = $default; UpdatedBy = 900 })[0].Rows[0].RowsAffected }
function Get-Allowed([int]$account) {
    $rows = (Invoke-Rows "SELECT ModelId, CredentialId, IsDefault FROM AIAssistant.fn_AccountModel_AllowedAll($account) ORDER BY ISNULL(SizeTier, 255), ModelId").Rows
    return (($rows | ForEach-Object { "$($_.ModelId)@$($_.CredentialId)" + $(if ($_.IsDefault) { '*' } else { '' }) }) -join ',')
}
function Get-Keys([int]$account) { return , (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 7; Id = $account })[0] }

# ---- clean start (rows of earlier harnesses) ---------------------------------------------------------------------------------------------------------
foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
[void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p4-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p4-%'")
[void](Invoke-Sql "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p4-%'")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")
foreach ($id in 7301..7307) { [void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = $id) INSERT INTO dbo.Diocese (Id, Name) VALUES ($id, N'P4 Diocese $id')") }
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = 7401) INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId) VALUES (7401, 7301, NULL, N'p4-user1@example.invalid', N'P4', N'User One', 1)")

try {
    $mkProvider = { param($code, $name) (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = $name; Code = $code; Kind = 4; BaseUrl = "https://api.$code.example.org/v1"; CreatedBy = 900 })[0].Rows[0].Id }
    $gem = & $mkProvider 'p4-gem' 'P4 Gemini'
    $grok = & $mkProvider 'p4-grok' 'P4 Grok'
    $third = & $mkProvider 'p4-third' 'P4 Third'
    $mkModel = { param($provider, $code, $tier) (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $provider; ModelCode = $code; DisplayName = $code; SizeTier = $tier; CreatedBy = 900 })[0].Rows[0].Id }
    $gs = & $mkModel $gem 'p4-gem-small' 1
    $gl = & $mkModel $gem 'p4-gem-large' 3
    $km = & $mkModel $grok 'p4-grok-medium' 2
    $kl = & $mkModel $grok 'p4-grok-large' 3
    $t1 = & $mkModel $third 'p4-third-one' 1
    $pkGem = Add-PlatformKey $gem 'P4 platform gem'
    $pkGrok = Add-PlatformKey $grok 'P4 platform grok'
    $pkThird = Add-PlatformKey $third 'P4 platform third'

    # ---- 1. script 047: the table, the indexes and the migration ---------------------------------------------------------------------------------------
    Test-Check '047: the table exists with its primary key, its two foreign keys and the credential index' "$(Invoke-Sql "SELECT COUNT(1) FROM sys.tables WHERE name = N'TenantAiAccountKey'")/$(Invoke-Sql "SELECT COUNT(1) FROM sys.key_constraints WHERE name = N'PK_TenantAiAccountKey'")/$(Invoke-Sql "SELECT COUNT(1) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'AIAssistant.TenantAiAccountKey')")/$(Invoke-Sql "SELECT COUNT(1) FROM sys.indexes WHERE name = N'IX_TenantAiAccountKey_CredentialId'")" '1/1/2/1'
    Test-Check '047: the columns are AccountId, CredentialId, IsActive, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt' ((Invoke-Sql "SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY column_id) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.TenantAiAccountKey')")) 'AccountId,CredentialId,IsActive,CreatedBy,CreatedAt,UpdatedBy,UpdatedAt'
    # a legacy state: four accounts written the way the old single-key model wrote them
    $mig1 = New-Account 7301   # platform key only (KeyMode 1)
    $mig2 = New-Account 7302   # platform key and an active own key
    $mig3 = New-Account 7303   # no platform key, an active own key
    $mig4 = New-Account 7304   # a platform key and a DISABLED own key only
    $mig5 = New-Account 7305   # nothing
    $ck2 = (Add-OwnKey $mig2 $gem 'mig2 own').Id
    $ck3 = (Add-OwnKey $mig3 $gem 'mig3 own').Id
    $ck4 = (Add-OwnKey $mig4 $gem 'mig4 own').Id
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 3 WHERE Id = $ck4")
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = $pkGem, KeyMode = 1 WHERE Id IN ($mig1, $mig4); UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = $pkGrok, KeyMode = 1 WHERE Id = $mig2; UPDATE AIAssistant.TenantAiAccount SET KeyMode = 1 WHERE Id IN ($mig3, $mig5)")
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET KeyMode = 2 WHERE Id = $mig4")
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountKey")
    $script047 = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant\047_AIAssistant_TenantAccountKey.sql'
    $batches = [regex]::Split((Get-Content -Raw -Encoding UTF8 $script047), '(?m)^GO\s*$') | Where-Object { $_.Trim() -ne '' }
    foreach ($b in $batches) { [void](Invoke-Sql $b) }
    Test-Check '047: every PlatformCredentialId became an ACTIVE link row (three accounts)' (Invoke-Sql "SELECT STRING_AGG(CONCAT(AccountId, '-', CredentialId, '-', IsActive), ',') WITHIN GROUP (ORDER BY AccountId) FROM AIAssistant.TenantAiAccountKey") "$mig1-$pkGem-1,$mig2-$pkGrok-1,$mig4-$pkGem-1"
    Test-Check '047: KeyMode is 2 only for an account with an ACTIVE own key (mig2 and mig3), else 1 (mig1, mig4 whose own key is disabled, mig5)' (Invoke-Sql "SELECT STRING_AGG(CONCAT(Id, ':', KeyMode), ',') WITHIN GROUP (ORDER BY Id) FROM AIAssistant.TenantAiAccount WHERE Id IN ($mig1, $mig2, $mig3, $mig4, $mig5)") "$mig1`:1,$mig2`:2,$mig3`:2,$mig4`:1,$mig5`:1"
    foreach ($b in $batches) { [void](Invoke-Sql $b) }
    Test-Check '047: the migration is idempotent (run again: the same three rows, nothing duplicated)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey") 3
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = $ck3 WHERE Id = $mig5")
    foreach ($b in $batches) { [void](Invoke-Sql $b) }
    Test-Check '047: a client key named as PlatformCredentialId is never linked' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey WHERE AccountId = $mig5") 0
    Test-Check '047: the migration left the old columns in place' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE Id = $mig1 AND PlatformCredentialId = $pkGem") 1
    Test-Throws '047: a link row cannot point at a credential that does not exist (foreign key)' { Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountKey (AccountId, CredentialId) VALUES ($mig5, 99999999)" }
    Test-Throws '047: one link row per account and credential (primary key)' { Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountKey (AccountId, CredentialId) VALUES ($mig1, $pkGem)" }
    # leave the migration accounts: the link rows and the keys are removed so the scenarios below start clean
    foreach ($table in 'TenantAiAccountKey', 'ApiCredentialEvent', 'TenantAiAccountEvent') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential WHERE Source = 2")
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
    [void](Invoke-Sql "DELETE FROM AIAssistant.ConfigAuditLog")

    # ---- 2. script 050: many own keys, one active per provider ------------------------------------------------------------------------------------------
    $A = New-Account 7301
    $k1 = Add-OwnKey $A $gem 'A gem 1'
    Test-Check '050: the first key of an account replaces nothing (ReplacedKeyId NULL) and returns its id' "$($k1.Id -gt 0)/$($k1.ReplacedKeyId -is [DBNull])" 'True/True'
    $k2 = Add-OwnKey $A $grok 'A grok 1'
    Test-Check '050: a key of ANOTHER provider coexists: both active, nothing replaced' "$(Invoke-Sql "SELECT STRING_AGG(CONCAT(ProviderId, ':', Status), ',') WITHIN GROUP (ORDER BY ProviderId) FROM AIAssistant.ApiCredential WHERE AccountId = $A")/$($k2.ReplacedKeyId -is [DBNull])" "$gem`:1,$grok`:1/True"
    $k3 = Add-OwnKey $A $gem 'A gem 2'
    Test-Check '050: a second key of the SAME provider replaces only that one (the old is Disabled, the Grok key untouched), ReplacedKeyId names the old key' "$(Invoke-Sql "SELECT CONCAT((SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $($k1.Id)), '/', (SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $($k2.Id)), '/', (SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $($k3.Id)))")/$($k3.ReplacedKeyId -eq $k1.Id)" '3/1/1/True'
    Test-Check '050: the replaced key has a Replaced event and the key history is kept (3 rows for the account)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $($k1.Id) AND EventType = N'Replaced'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE AccountId = $A")" '1/3'
    Test-Check '050: the account KeyMode is 2 (kept for compatibility), one history row and one audit row for it' "$(Invoke-Sql "SELECT KeyMode FROM AIAssistant.TenantAiAccount WHERE Id = $A")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $A AND Detail LIKE N'Key mode set%'")" '2/1'
    Test-Check '050: usp_CustomerKey_Add: an unknown account answers -1, an inactive or unknown provider -2, both with a NULL ReplacedKeyId' "$((Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = 999999; ProviderId = $gem; Label = 'x'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id)/$((Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $A; ProviderId = 999999; Label = 'x'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id)" '-1/-2'
    $ka = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; AccountId = $A; ProviderId = $third; Source = 2; Label = 'A third'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0]
    Test-Check '050: ActionId 1 of usp_ApiCredential_Manage returns Id and ReplacedKeyId; a platform key by name is unchanged (Source 1, no replace)' "$($ka.Id -gt 0)/$($ka.ReplacedKeyId -is [DBNull])/$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; ProviderId = $gem; Source = 1; Label = 'P4 by name'; KeyRef = 'p4-by-name'; CreatedBy = 900 })[0].Rows[0].ReplacedKeyId -is [DBNull])" 'True/True/True'
    # staff enable of the old Gemini key: the new Gemini key is replaced, the Grok key and the Third key stay
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $k1.Id; Status = 1; IsTest = 0; UpdatedBy = 900 })
    Test-Check '050: enabling a disabled key disables only the OTHER active key of the SAME provider (Gemini swaps, Grok and Third stay active)' (Invoke-Sql "SELECT STRING_AGG(CONCAT(Id, ':', Status), ',') WITHIN GROUP (ORDER BY Id) FROM AIAssistant.ApiCredential WHERE AccountId = $A") "$($k1.Id)`:1,$($k2.Id)`:1,$($k3.Id)`:3,$($ka.Id)`:1"
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $k3.Id; Status = 1; IsTest = 1; UpdatedBy = 900 })
    Test-Check '050: a connection test that re-activates a disabled key keeps the one-active-per-provider rule too' (Invoke-Sql "SELECT STRING_AGG(CONCAT(Id, ':', Status), ',') WITHIN GROUP (ORDER BY Id) FROM AIAssistant.ApiCredential WHERE AccountId = $A AND ProviderId = $gem") "$($k1.Id)`:3,$($k3.Id)`:1"
    Test-Check '050: the cipher text is in no history or audit row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE AfterJson LIKE N'%CipherText%' OR BeforeJson LIKE N'%CipherText%'") 0
    # a different account is never touched
    $B = New-Account 7302
    [void](Add-OwnKey $B $gem 'B gem')
    Test-Check '050: a key of another account is never replaced' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE AccountId = $B AND Status = 1") 1

    # ---- 3. script 048: the usable keys and the allowed models across all keys ------------------------------------------------------------------------
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $($ka.Id); DELETE FROM AIAssistant.ApiCredential WHERE AccountId = $A AND Id = $($ka.Id)")   # leave account A with its Gemini (k3) and Grok (k2) keys
    $usable = Invoke-Rows "SELECT * FROM AIAssistant.fn_AccountKey_Usable($A) ORDER BY ProviderId"
    Test-Check '048: the usable keys of account A are its two active own keys, each used for its provider' (($usable.Rows | ForEach-Object { "$($_.CredentialId)/$($_.KeySource)/$([int]$_.IsUsedForProvider)" }) -join ',') "$($k3.Id)/2/1,$($k2.Id)/2/1"
    Test-Check '048: fn_AccountKey_Usable returns the provider data the callers need' ((@('CredentialId', 'KeySource', 'ProviderId', 'ProviderCode', 'ProviderKind', 'ProviderName', 'BaseUrl', 'IsUsedForProvider') | Where-Object { $usable.Columns.Contains($_) }).Count) 8
    Test-Check '048: account A, no chosen models: every active model of BOTH providers, each with the key of its own provider, the smallest model is the default' (Get-Allowed $A) "$gs@$($k3.Id)*,$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)"
    $cols = (Invoke-Rows "SELECT * FROM AIAssistant.fn_AccountModel_AllowedAll($A)").Columns
    Test-Check '048: fn_AccountModel_AllowedAll returns ModelId, ModelCode, DisplayName, SizeTier, ProviderId, ProviderName, ProviderCode, ProviderKind, CredentialId, KeySource, BaseUrl, IsDefault' ((@('ModelId', 'ModelCode', 'DisplayName', 'SizeTier', 'ProviderId', 'ProviderName', 'ProviderCode', 'ProviderKind', 'CredentialId', 'KeySource', 'BaseUrl', 'IsDefault') | Where-Object { $cols.Contains($_) }).Count) 12
    # the customer's chosen set
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($A, $gl, 0), ($A, $km, 1)")
    Test-Check '048: chosen models restrict across providers and the marked default wins' (Get-Allowed $A) "$km@$($k2.Id)*,$gl@$($k3.Id)"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")
    # rows of a provider the account has NO usable key for are ignored; all rows ignored = all
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($A, $t1, 1)")
    Test-Check '048: every chosen row is of a provider with no usable key: all rows are ignored, the set is "all", the marked default is ignored too' (Get-Allowed $A) "$gs@$($k3.Id)*,$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)"
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($A, $kl, 0)")
    Test-Check '048: a stale row (provider without a key) is ignored next to a valid row: only the valid row restricts' (Get-Allowed $A) "$kl@$($k2.Id)*"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")
    # the key's own restriction (ApiCredentialModel) still applies
    [void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId) VALUES ($($k3.Id), $gl)")
    Test-Check '048: a key restricted to one model allows only that model of its provider (the Grok key still allows all of its own)' (Get-Allowed $A) "$km@$($k2.Id)*,$gl@$($k3.Id),$kl@$($k2.Id)"
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $($k3.Id)")
    # an inactive chosen model keeps the restriction: the set can be empty
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($A, $gs); UPDATE AIAssistant.Model SET IsActive = 0 WHERE Id = $gs")
    Test-Check '048: a chosen model that is inactive keeps the restriction: the set is EMPTY (staff notice)' (Get-Allowed $A) ''
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 1 WHERE Id = $gs; DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")
    # the setting DefaultModelCode, if it is in the set
    [void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'p4-grok-large' WHERE SettingKey = N'DefaultModelCode'")
    Test-Check '048: the setting DefaultModelCode names the default when no model is marked and it is allowed' (Get-Allowed $A) "$gs@$($k3.Id),$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)*"
    [void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")
    # a disabled, an invalid and an expired key are not usable
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 2 WHERE Id = $($k2.Id)")
    Test-Check '048: an Invalid key is not usable: only the Gemini models remain' (Get-Allowed $A) "$gs@$($k3.Id)*,$gl@$($k3.Id)"
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 1, ExpiresOn = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE Id = $($k2.Id)")
    Test-Check '048: an expired key is not usable' (Get-Allowed $A) "$gs@$($k3.Id)*,$gl@$($k3.Id)"
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET ExpiresOn = DATEADD(DAY, 1, SYSUTCDATETIME()) WHERE Id = $($k2.Id)")
    Test-Check '048: a key that expires tomorrow is usable' (Get-Allowed $A) "$gs@$($k3.Id)*,$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)"
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET ExpiresOn = NULL WHERE Id = $($k2.Id); UPDATE AIAssistant.Provider SET IsActive = 0 WHERE Id = $grok")
    Test-Check '048: a key of an inactive provider is not usable' (Get-Allowed $A) "$gs@$($k3.Id)*,$gl@$($k3.Id)"
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 1 WHERE Id = $grok")

    # ---- 4. own key before platform key, links ---------------------------------------------------------------------------------------------------------
    Test-Check '051: linking a platform key: RowsAffected 1 (a new link)' (Set-Link $A $pkGem) 1
    Test-Check '051: linking it again is idempotent: RowsAffected 0, no second row' "$(Set-Link $A $pkGem)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey WHERE AccountId = $A")" '0/1'
    Test-Check '048: a provider with BOTH an own key and a platform key: the OWN key is the one used' (Get-Allowed $A) "$gs@$($k3.Id)*,$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)"
    Test-Check '048: IsUsedForProvider is 1 for the own key and 0 for the platform key of the same provider' "$(Invoke-Sql "SELECT CONCAT(CAST(IsUsedForProvider AS int), '/', KeySource) FROM AIAssistant.fn_AccountKey_Usable($A) WHERE CredentialId = $($k3.Id)")/$(Invoke-Sql "SELECT CONCAT(CAST(IsUsedForProvider AS int), '/', KeySource) FROM AIAssistant.fn_AccountKey_Usable($A) WHERE CredentialId = $pkGem")" '1/2/0/1'
    Test-Check '051: a platform key of a provider with no own key is added to the models (Third)' "$(Set-Link $A $pkThird)/$(Get-Allowed $A)" "1/$gs@$($k3.Id)*,$t1@$pkThird,$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)"
    # a key restriction that excludes a model of the own key lets the platform key serve it
    [void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId) VALUES ($($k3.Id), $gl)")
    Test-Check '048: when the own key cannot serve a model (its restriction) the linked platform key of that provider serves it' (Get-Allowed $A) "$gs@$pkGem*,$t1@$pkThird,$km@$($k2.Id),$gl@$($k3.Id),$kl@$($k2.Id)"
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $($k3.Id)")
    Test-Check '051: switch the link off: RowsAffected 1, the platform key is no longer used' "$(Set-LinkActive $A $pkThird 0)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.fn_AccountModel_AllowedAll($A) WHERE ModelId = $t1")" '1/0'
    Test-Check '051: switching it off again changes nothing and writes no event (RowsAffected 1, idempotent)' "$(Set-LinkActive $A $pkThird 0)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $A AND EventType = N'Key unlinked'")" '1/1'
    Test-Check '051: linking again re-activates the same row (RowsAffected 1, still one row for the pair)' "$(Set-Link $A $pkThird)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey WHERE AccountId = $A AND CredentialId = $pkThird AND IsActive = 1")" '1/1'
    Test-Check '051: the events and the audit rows: Key linked twice for Third, once for Gem, Key unlinked once' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $A AND EventType = N'Key linked'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $A AND EventType = N'Key unlinked'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'TenantAiAccountKey' AND RecordId LIKE N'$A-%'")" '3/1/4'
    $v0 = [int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
    [void](Set-LinkActive $A $pkThird 0); [void](Set-Link $A $pkThird)
    Test-Check '051: every link change bumps ConfigVersion once; a no-change call does not' (([int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")) - $v0) 2
    Test-Check '051: link refusals: -1 no such account, -2 a client key, -2 an unknown key, -3 a disabled platform key, -4 an inactive provider' "$(Set-Link 999999 $pkGem)/$(Set-Link $A $k3.Id)/$(Set-Link $A 999999)" '-1/-2/-2'
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 3 WHERE Id = $pkGrok")
    Test-Check '051: a platform key that is not Active cannot be linked (-3)' (Set-Link $A $pkGrok) -3
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 1 WHERE Id = $pkGrok; UPDATE AIAssistant.Provider SET IsActive = 0 WHERE Id = $third")
    Test-Check '051: a platform key of an inactive provider cannot be linked (-4)' (Set-Link $B $pkThird) -4
    Test-Check '051: switching a link on to an inactive provider is refused (-4); switching it off is always allowed' "$(Set-LinkActive $A $pkThird 1)/$(Set-LinkActive $A $pkThird 0)" '-4/1'
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 1 WHERE Id = $third")
    Test-Check '051: switch refusals: no such account -1, no such link 0' "$(Set-LinkActive 999999 $pkThird 1)/$(Set-LinkActive $B $pkThird 1)" '-1/0'
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 3 WHERE Id = $pkThird")
    Test-Check '051: switching a link on to a disabled key is refused (-3)' (Set-LinkActive $A $pkThird 1) -3
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 1 WHERE Id = $pkThird")
    Test-Check '051: the refused calls wrote no link row and no event' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey WHERE AccountId = $B")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey WHERE CredentialId = $pkGrok")" '0/0'
    [void](Set-LinkActive $A $pkThird 1)

    # ---- 5. script 051: the key list (ActionId 7) -------------------------------------------------------------------------------------------------------
    [void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId) VALUES ($pkGem, $gs)")
    $keys = Get-Keys $A
    Test-Check '051: the key list has the columns KeyId, Source, ProviderId, ProviderName, ProviderKind, Label, Last4, Status, IsLinkActive, ExpiresOn, LastValidatedOn, CreatedAt, ModelCount, UsedForProvider' ((@('KeyId', 'Source', 'ProviderId', 'ProviderName', 'ProviderKind', 'Label', 'Last4', 'Status', 'IsLinkActive', 'ExpiresOn', 'LastValidatedOn', 'CreatedAt', 'ModelCount', 'UsedForProvider') | Where-Object { $keys.Columns.Contains($_) }).Count) 14
    Test-Check '051: the key list holds own keys (history included) and the linked platform keys, ordered by provider name then own before platform then newest first' (($keys.Rows | ForEach-Object { "$($_.KeyId)/$($_.Source)" }) -join ',') "$($k3.Id)/2,$($k1.Id)/2,$pkGem/1,$($k2.Id)/2,$pkThird/1"
    Test-Check '051: the key list shows the credential status, IsLinkActive (1 for an own key), the restriction count and the key used for its provider' (($keys.Rows | ForEach-Object { "$($_.KeyId):$($_.Status):$([int]$_.IsLinkActive):$($_.ModelCount):$([int]$_.UsedForProvider)" }) -join ',') "$($k3.Id):1:1:0:1,$($k1.Id):3:1:0:0,$($pkGem):1:1:1:0,$($k2.Id):1:1:0:1,$($pkThird):1:1:0:1"
    [void](Set-LinkActive $A $pkThird 0)
    Test-Check '051: an unlinked platform key stays in the list with IsLinkActive 0 and is not the key used' (((Get-Keys $A).Rows | Where-Object { $_.KeyId -eq $pkThird } | ForEach-Object { "$([int]$_.IsLinkActive)/$([int]$_.UsedForProvider)" })) '0/0'
    Test-Check '051: the list never returns a key value, cipher text or master key id' ((@('CipherText', 'MasterKeyId', 'KeyRef') | Where-Object { $keys.Columns.Contains($_) }).Count) 0
    Test-Check '051: an account with one own key and no link lists that one key; an unknown account lists none' "$((Get-Keys $B).Rows.Count)/$((Get-Keys 999999).Rows.Count)" '1/0'
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $pkGem")
    [void](Set-LinkActive $A $pkThird 1)

    # ---- 6. script 049: the key follows the model (the owner's scenario) ----------------------------------------------------------------------------------
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountKey WHERE AccountId = $A")
    $r = Resolve-User 7301 $null
    Test-Check '049: no requested model: the default (the smallest, a Gemini model) with the GEMINI key and its provider columns' "$($r.ReasonCode)/$($r.ModelId -eq $gs)/$($r.CredentialId -eq $k3.Id)/$($r.ProviderId -eq $gem)/$($r.ProviderCode)/$($r.KeySource)/$($r.ProviderKind)/$($r.BaseUrl)" '0/True/True/True/p4-gem/2/4/https://api.p4-gem.example.org/v1'
    $r = Resolve-User 7301 $km
    Test-Check '049: a Grok model requested: the GROK key and the Grok provider are answered' "$($r.ReasonCode)/$($r.ModelId -eq $km)/$($r.CredentialId -eq $k2.Id)/$($r.ProviderId -eq $grok)/$($r.ProviderCode)/$($r.RequestedModelAllowed)/$($r.AllowedModelCount)" '0/True/True/True/p4-grok/True/4'
    $r = Resolve-User 7301 $gl
    Test-Check '049: a Gemini model requested: the Gemini key again' "$($r.ModelId -eq $gl)/$($r.CredentialId -eq $k3.Id)/$($r.ProviderCode)" 'True/True/p4-gem'
    $r = Resolve-User 7301 $t1
    Test-Check '049: a model of a provider the customer has no key for is not allowed: the default answers and RequestedModelAllowed is 0' "$($r.ReasonCode)/$($r.RequestedModelAllowed)/$($r.ModelId -eq $gs)" '0/False/True'
    $r = Resolve-Account $A
    Test-Check '049: the staff test message (usp_Access_ResolveAccount) uses the default model and its key' "$($r.ReasonCode)/$($r.ModelId -eq $gs)/$($r.CredentialId -eq $k3.Id)/$($r.AllowedModelCount)" '0/True/True/4'
    Test-Check '049: every column of the earlier scripts is still there and there are two result sets' "$((@('ReasonCode', 'AccountId', 'TenantType', 'AccountDioceseId', 'AccountParishId', 'UserLanguage', 'DefaultLanguage', 'AssistantName', 'Greeting', 'Tone', 'SupportContactTextEn', 'SupportContactTextEs', 'CredentialId', 'KeySource', 'ProviderId', 'ProviderCode', 'ProviderKind', 'BaseUrl', 'ModelId', 'ModelCode', 'IsWarning', 'ConfigVersion', 'AllowedModelCount', 'RequestedModelAllowed', 'ModelDisplayName', 'ModelSizeTier') | Where-Object { (Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = 7301; ParishId = $null; UserId = 7401; RequestedModelId = $null })[0].Columns.Contains($_) }).Count)/$((Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = 7301; ParishId = $null; UserId = 7401; RequestedModelId = $null }).Count)" '26/2'
    # a platform key serves a model when the customer has no own key for that provider: with no limit on the key it has NO limit (script 054: reason 7 is retired)
    $C = New-Account 7303
    [void](Set-Link $C $pkGrok)
    $r = Resolve-User 7303 $null
    Test-Check '054: an account with only a platform key and NO limit on it: 0 Ok, the key is the platform key' "$($r.ReasonCode)/$($r.CredentialId -eq $pkGrok)/$($r.KeySource)" "0/True/1"
    $gmodels = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $pkGrok"
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $pkGrok; TokenLimit = 1000; LimitPeriod = 1; UpdatedBy = 900 })
    $r = Resolve-User 7303 $null
    Test-Check '054: a key limit under the reserve: 6 LimitReached' $r.ReasonCode 6
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $pkGrok; TokenLimit = 100000; LimitPeriod = 1; UpdatedBy = 900 })
    $r = Resolve-User 7303 $null
    Test-Check '049/054: with a key limit that has tokens: Ok, the Grok platform key, the smallest Grok model' "$($r.ReasonCode)/$($r.CredentialId -eq $pkGrok)/$($r.ModelId -eq $km)/$($r.KeySource)" '0/True/True/1'
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $pkGrok; TokenLimit = $null; LimitPeriod = 1; UpdatedBy = 900 })
    Test-Check '053: the limit removed again: Ok, no active key budget (the budget row stays, switched off)' "$((Resolve-User 7303 $null).ReasonCode)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pkGrok AND IsActive = 0")" '0/1'
    # own over platform for the same provider
    $c1 = Add-OwnKey $C $grok 'C grok own'
    $r = Resolve-User 7303 $null
    Test-Check '049: the same provider has an own key AND a platform key: the OWN key is used (source 2)' "$($r.ReasonCode)/$($r.CredentialId -eq $c1.Id)/$($r.KeySource)" '0/True/2'
    # a platform key of a second provider next to an own key: the key follows the model, own Grok and platform Gemini
    [void](Set-Link $C $pkGem)
    $r = Resolve-User 7303 $gl
    Test-Check '049: an own Grok key and a linked platform Gemini key: a Gemini model uses the PLATFORM key (source 1) ...' "$($r.ReasonCode)/$($r.CredentialId -eq $pkGem)/$($r.KeySource)/$($r.ProviderCode)" '0/True/1/p4-gem'
    $r = Resolve-User 7303 $kl
    Test-Check '049: ... and a Grok model the OWN key (source 2)' "$($r.CredentialId -eq $c1.Id)/$($r.KeySource)/$($r.ProviderCode)" 'True/2/p4-grok'
    # the platform key budget applies to the key of the resolved model: a key budget with no tokens blocks only the platform models
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $pkGem; TokenLimit = 1000; LimitPeriod = 1; UpdatedBy = 900 })
    $kb = Invoke-Sql "SELECT Id FROM AIAssistant.TokenBudget WHERE ScopeType = 1 AND ScopeId = $pkGem"
    Test-Check '049/054: the key limit of the platform Gemini key (under the reserve) blocks a Gemini model (6) ...' "$((Resolve-User 7303 $gl).ReasonCode)/$((Resolve-User 7303 $kl).ReasonCode)" '6/0'
    [void](Invoke-Sql "UPDATE AIAssistant.TokenBudget SET IsActive = 0 WHERE Id = $kb")
    # reasons 4, 5, 8
    $D = New-Account 7304
    Test-Check '049: no key at all -> 4 NoKey (both procedures)' "$((Resolve-User 7304 $null).ReasonCode)/$((Resolve-Account $D).ReasonCode)" '4/4'
    $dk = Add-OwnKey $D $gem 'D gem'
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 2 WHERE Id = $($dk.Id)")
    Test-Check '049: keys exist but none is usable (Invalid) -> 5 KeyInvalid' "$((Resolve-User 7304 $null).ReasonCode)/$((Resolve-Account $D).ReasonCode)" '5/5'
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 3 WHERE Id = $($dk.Id)")
    Test-Check '049: a key the staff disabled is not a configured key any more -> 4 NoKey' "$((Resolve-User 7304 $null).ReasonCode)" 4
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 1, ExpiresOn = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE Id = $($dk.Id)")
    Test-Check '049: an expired Active key -> 5 KeyInvalid' (Resolve-User 7304 $null).ReasonCode 5
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET ExpiresOn = NULL WHERE Id = $($dk.Id)")
    Test-Check '049: a usable key and an Ok chain' (Resolve-User 7304 $null).ReasonCode 0
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($D, $gl); UPDATE AIAssistant.Model SET IsActive = 0 WHERE Id = $gl")
    $r = Resolve-User 7304 $null
    Test-Check '049: usable keys but the chosen model is inactive -> 8 NoModel, no model and no key answered' "$($r.ReasonCode)/$($r.ModelId -is [DBNull])/$($r.CredentialId -is [DBNull])/$($r.AllowedModelCount)" '8/True/True/0'
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 1 WHERE Id = $gl; DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $D")
    Test-Check '049: a linked platform key that is Disabled is not usable -> 5 (the link is a configured key)' "$(Set-Link $D $pkThird)" 1
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 3 WHERE Id = $($dk.Id); UPDATE AIAssistant.ApiCredential SET Status = 3 WHERE Id = $pkThird")
    Test-Check '049: only a Disabled linked platform key: 5 KeyInvalid' (Resolve-User 7304 $null).ReasonCode 5
    [void](Invoke-Sql "UPDATE AIAssistant.ApiCredential SET Status = 1 WHERE Id = $($dk.Id) OR Id = $pkThird")
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET IsEnabled = 0 WHERE Id = $D")
    Test-Check '049: the earlier checks come first: a switched-off account -> 2 Disabled, an unknown diocese -> 1 NoAccount' "$((Resolve-User 7304 $null).ReasonCode)/$((Resolve-User 999999 $null).ReasonCode)" '2/1'
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET IsEnabled = 1, AllowAllUsers = 0 WHERE Id = $D")
    Test-Check '049: the user check is unchanged (not allowed -> 3)' (Resolve-User 7304 $null).ReasonCode 3
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET AllowAllUsers = 1 WHERE Id = $D")
    # KeyMode, PlatformCredentialId and FallbackToPlatform no longer drive anything
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET KeyMode = 1, PlatformCredentialId = $pkGrok, FallbackToPlatform = 1 WHERE Id = $A")
    $r = Resolve-User 7301 $null
    Test-Check '049: the legacy columns are not read: KeyMode 1 with a PlatformCredentialId that is NOT linked still resolves the own Gemini key' "$($r.ReasonCode)/$($r.CredentialId -eq $k3.Id)" '0/True'
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET KeyMode = 2, PlatformCredentialId = NULL, FallbackToPlatform = 0 WHERE Id = $A")

    # ---- 7. script 051: usp_TenantAccount_Manage insert, update and get ---------------------------------------------------------------------------------
    $E = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7305; IsEnabled = 1; KeyMode = 2; PlatformCredentialId = $pkGem; FallbackToPlatform = 1; AllowAllUsers = 1; ModelIds = "$gs,$km"; DefaultModelId = $km; CreatedBy = 900 })[0].Rows[0].Id
    Test-Check '051: insert accepts and IGNORES KeyMode, PlatformCredentialId and FallbackToPlatform (stored 1 / NULL / 0, no link row); a model of any provider is accepted when no key exists yet' "$($E -gt 0)/$(Invoke-Sql "SELECT CONCAT(KeyMode, '/', ISNULL(CAST(PlatformCredentialId AS varchar(10)), 'null'), '/', CAST(FallbackToPlatform AS int)) FROM AIAssistant.TenantAiAccount WHERE Id = $E")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey WHERE AccountId = $E")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $E")" 'True/1/null/0/0/2'
    Test-Check '051: insert: -4 an unknown model, -6 a default outside the chosen models; the retired -2 and -5 are never answered' "$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7306; ModelIds = '999999'; CreatedBy = 900 })[0].Rows[0].Id)/$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7306; ModelIds = "$gs"; DefaultModelId = $km; CreatedBy = 900 })[0].Rows[0].Id)/$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7306; PlatformCredentialId = $k3.Id; CreatedBy = 900 })[0].Rows[0].Id -gt 0)" '-4/-6/True'
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountEvent WHERE AccountId IN (SELECT Id FROM AIAssistant.TenantAiAccount WHERE DioceseId = 7306); DELETE FROM AIAssistant.TenantAiAccount WHERE DioceseId = 7306")
    Test-Check '051: insert errors: no such diocese -1, a second account for a diocese -3' "$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 999999; CreatedBy = 900 })[0].Rows[0].Id)/$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7305; CreatedBy = 900 })[0].Rows[0].Id)" '-1/-3'
    # update: the legacy columns are neither written nor validated; the models are checked against the usable keys
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET KeyMode = 1, PlatformCredentialId = $pkGem WHERE Id = $A")
    $u = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $A; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'Ana'; AllowAllUsers = 1; KeyMode = 2; PlatformCredentialId = $k3.Id; FallbackToPlatform = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected
    Test-Check '051: update accepts and IGNORES the three legacy columns: RowsAffected 1 and the stored values are exactly as before' "$u/$(Invoke-Sql "SELECT CONCAT(KeyMode, '/', PlatformCredentialId, '/', CAST(FallbackToPlatform AS int)) FROM AIAssistant.TenantAiAccount WHERE Id = $A")" "1/1/$pkGem/0"
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET KeyMode = 2, PlatformCredentialId = NULL WHERE Id = $A")
    Test-Check '051: update with models of the providers of the usable keys (Gemini and Grok) is saved with the marked default' "$(Save-Models $A "$gs,$kl" $kl)/$(Invoke-Sql "SELECT STRING_AGG(CONCAT(ModelId, ':', CAST(IsDefault AS int)), ',') WITHIN GROUP (ORDER BY ModelId) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")" "1/$gs`:0,$kl`:1"
    Test-Check '051: the allowed set and the resolved default follow the saved models and keys (Grok model: the Grok key)' "$(Get-Allowed $A)/$((Resolve-User 7301 $null).CredentialId -eq $k2.Id)" "$gs@$($k3.Id),$kl@$($k2.Id)*/True"
    Test-Check '051: a model of a provider the customer has NO usable key for is refused (-3) and nothing is saved' "$(Save-Models $A "$t1" $null)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")" '-3/2'
    Test-Check '051: -2 an unknown or inactive model, -4 a default outside the chosen models' "$(Save-Models $A '999999' $null)/$(Save-Models $A "$gs" $kl)" '-2/-4'
    Test-Check '051: an empty list means ALL (rows removed); NULL leaves the models as they are' "$(Save-Models $A '' $null)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")/$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = $A; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'Ana'; AllowAllUsers = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected)" '1/0/1'
    Test-Check '051: an account whose keys are not usable (Invalid) accepts models of any provider (checked again at chat time and when keys exist)' "$(Save-Models $E "$gs" $null)" 1
    Test-Check '051: update of an unknown account: RowsAffected 0' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 2; Id = 999999; AssistantName = 'x'; UpdatedBy = 900 })[0].Rows[0].RowsAffected 0
    # get one
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($A, $gs, 0), ($A, $t1, 0)")
    $get = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $A }
    Test-Check '051/055: get one returns SEVEN result sets (the models of each key are new)' $get.Count 7
    Test-Check '051: the account row carries Status and StatusReason (and the old KeyMode, PlatformCredentialId and FallbackToPlatform columns)' ((@('Status', 'StatusReason', 'KeyMode', 'PlatformCredentialId', 'FallbackToPlatform') | Where-Object { $get[0].Columns.Contains($_) }).Count) 5
    Test-Check '051: the third result set is the key list (the same rows and columns as ActionId 7)' "$($get[2].Rows.Count)/$((@('KeyId', 'Source', 'ProviderName', 'IsLinkActive', 'ModelCount', 'UsedForProvider') | Where-Object { $get[2].Columns.Contains($_) }).Count)" "$((Get-Keys $A).Rows.Count)/6"
    Test-Check '051: the models set flags a stale row (Third has no usable key of the account) and not the valid one' (($get[5].Rows | ForEach-Object { "$($_.ModelId):$([int]$_.IsStale)" }) -join ',') "$gs`:0,$t1`:1"
    Test-Check '051: get one of an unknown account has no account row' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = 999999 })[0].Rows.Count 0
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")
    Test-Check '055: the budgets set shows only ACTIVE key limits of usable keys (account C: both platform key limits are switched off, no account-level budget shows)' ((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $C })[3].Rows.Count) 0
    Test-Throws '051: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 3 } }
    Test-Throws '051: an unknown ActionId (10) throws' { Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 10 } }
    Test-Check '051: the exists check (ActionId 6) is unchanged' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 6; TenantType = 1; DioceseId = 7301 })[0].Rows[0].Id $A

    # ---- 8. script 051: the status and its reason in the list and the detail ---------------------------------------------------------------------------
    function Get-StatusRows { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50; SortBy = 'TenantName' }) }
    function Get-Status([int]$account) { $row = ((Get-StatusRows)[0].Rows | Where-Object { $_.Id -eq $account }); return "$($row.Status)/$($row.StatusReason)" }
    function Get-DetailStatus([int]$account) { $row = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $account })[0].Rows[0]; return "$($row.Status)/$($row.StatusReason)" }
    $F = New-Account 7306
    Test-Check '051: an account with no key: Blocked (3) with reason 2 NoUsableKey, in the list and in the detail' "$(Get-Status $F)/$(Get-DetailStatus $F)" '3/2/3/2'
    $fk = Add-OwnKey $F $gem 'F gem'
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($F, $gl); UPDATE AIAssistant.Model SET IsActive = 0 WHERE Id = $gl")
    Test-Check '051: usable key but no allowed model: Blocked (3), reason 3 NoAllowedModel' "$(Get-Status $F)/$(Get-DetailStatus $F)" '3/3/3/3'
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET IsActive = 1 WHERE Id = $gl; DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $F")
    Test-Check '051: an own key and NO budget is not Blocked any more (the access check does not limit a client key): Active (1), reason 0' "$(Get-Status $F)/$(Get-DetailStatus $F)" '1/0/1/0'
    $bAcc = (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 3; ScopeId = 7306; CountsKeySource = 3; PeriodType = 1; WarnAtPercent = 80; HardStop = 1; CreatedBy = 900 })[0].Rows[0].Id
    Test-Check '055: an account-level (diocese) budget with no tokens is IGNORED: still Active (1), reason 0' "$(Get-Status $F)/$(Get-DetailStatus $F)" '1/0/1/0'
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $fk.Id; TokenLimit = 1000; LimitPeriod = 1; UpdatedBy = 900 })
    Test-Check '055: the own key limit is used up (under the reserve): Blocked (3), reason 4 LimitExhausted (also for an own key)' "$(Get-Status $F)/$(Get-DetailStatus $F)" '3/4/3/4'
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $fk.Id; TokenLimit = 100000; LimitPeriod = 1; UpdatedBy = 900 })
    Test-Check '055: a key limit with tokens: Active (1), reason 0' "$(Get-Status $F)/$(Get-DetailStatus $F)" '1/0/1/0'
    [void](Invoke-Sql "UPDATE AIAssistant.TokenBudget SET BalanceTokens = 10000 WHERE ScopeType = 1 AND ScopeId = $($fk.Id)")
    Test-Check '055: 90 percent of the key limit used: Warning (2), reason 0 (still allowed)' "$(Get-Status $F)/$(Get-DetailStatus $F)" '2/0/2/0'
    $fl = (Get-StatusRows)[0].Rows | Where-Object { $_.Id -eq $F }
    Test-Check '055: the list row carries the key limit numbers (balance, granted, used percent)' "$($fl.BalanceTokens)/$($fl.PeriodGrantedTokens)/$($fl.UsedPercent)" '10000/100000/90.00'
    Test-Check '055: the list sorted by BalanceTokens still works and scores every account' ((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50; SortBy = 'BalanceTokens'; SortDescending = 0 })[0].Rows.Count -gt 0) $true
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $fk.Id; TokenLimit = $null; LimitPeriod = 1; UpdatedBy = 900 })
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET IsEnabled = 0 WHERE Id = $F")
    Test-Check '051: a switched-off account: Disabled (4), reason 5, whatever else is wrong' "$(Get-Status $F)/$(Get-DetailStatus $F)" '4/5/4/5'
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET IsEnabled = 1 WHERE Id = $F")
    # a platform-key account: reason 1 (no token budget) is retired; a platform key with no limit never blocks
    $G = New-Account 7307
    [void](Set-Link $G $pkGrok)
    Test-Check '055: only a platform key and no limit: Active (1), reason 0 (reason 1 NoTokenBudget is retired)' "$(Get-Status $G)/$(Get-DetailStatus $G)" '1/0/1/0'
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $pkGrok; TokenLimit = 1000; LimitPeriod = 1; UpdatedBy = 900 })
    Test-Check '055: the limit of the platform key itself is used up: Blocked (3), reason 4' "$(Get-Status $G)/$(Get-DetailStatus $G)" '3/4/3/4'
    [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $pkGrok; TokenLimit = $null; LimitPeriod = 1; UpdatedBy = 900 })
    Test-Check '055: the limit removed: Active again' "$(Get-Status $G)" '1/0'    # the status filter and the total count
    $f3 = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50; StatusFilter = 3 }
    Test-Check '051: the status filter 3 (Blocked) keeps only Blocked rows, the reasons are returned and the total count agrees' "$((($f3[0].Rows | Where-Object { $_.Status -ne 3 }).Count))/$(($f3[0].Rows | Where-Object { $_.StatusReason -eq 0 }).Count)/$($f3[0].Rows.Count -eq $f3[1].Rows[0].TotalCount)" '0/0/True'
    $f4 = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50; StatusFilter = 4 }
    Test-Check '051: the status filter 4 (Disabled) finds none now and the count is 0' "$($f4[0].Rows.Count)/$($f4[1].Rows[0].TotalCount)" '0/0'
    $all = Get-StatusRows
    Test-Check '051: no filter: every account, one page, the total count equals the rows, and the row has StatusReason and ClientProviderName' "$($all[0].Rows.Count -eq $all[1].Rows[0].TotalCount)/$((@('Status', 'StatusReason', 'ClientProviderName', 'AllowedUserCount', 'UsedPercent') | Where-Object { $all[0].Columns.Contains($_) }).Count)" 'True/5'
    $p2 = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 2; PageSize = 2; SortBy = 'TenantName' }
    $p1 = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 2; SortBy = 'TenantName' }
    Test-Check '051: paging: two pages of two do not overlap and keep the sort (TenantName)' "$($p1[0].Rows.Count)/$($p2[0].Rows.Count)/$((@($p1[0].Rows.Id) + @($p2[0].Rows.Id) | Select-Object -Unique).Count)/$($p1[0].Rows[0].TenantName -le $p1[0].Rows[1].TenantName)" '2/2/4/True'
    $dsearch = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 50; SortBy = 'TenantName'; SortDescending = 1; Search = 'P4 Diocese 7301' }
    Test-Check '051: search by name prefix and a descending sort still work' "$($dsearch[0].Rows.Count)/$($dsearch[0].Rows[0].Id -eq $A)" '1/True'

    # ---- 9. script 052: the chat model list and the model picker ----------------------------------------------------------------------------------------
    $cm = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $A })[0]
    Test-Check '052: the chat model list of account A holds the models of BOTH providers, smallest first, the default flagged once, with ProviderName' "$($cm.Rows.Count)/$(@($cm.Rows | Where-Object { $_.IsDefault }).Count)/$(($cm.Rows | ForEach-Object { $_.ProviderName }) -join ',')/$((@('Id', 'DisplayName', 'SizeTier', 'IsDefault', 'ProviderName') | Where-Object { $cm.Columns.Contains($_) }).Count)" '4/1/P4 Gemini,P4 Grok,P4 Gemini,P4 Grok/5'
    Test-Check '052: the order is size, then provider, then name' (($cm.Rows | ForEach-Object { $_.Id }) -join ',') "$gs,$km,$gl,$kl"
    Test-Check '052: @CredentialId is accepted and ignored' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $A; CredentialId = 999999 })[0].Rows.Count) 4
    Test-Check '052: an account with no usable key or an unknown account lists nothing' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $B + 1000 })[0].Rows.Count)" 0
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($A, $kl, 1), ($A, $gs, 0)")
    $cm = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $A })[0]
    Test-Check '052: the chosen models only, the marked default flagged' (($cm.Rows | ForEach-Object { "$($_.Id):$([int]$_.IsDefault)" }) -join ',') "$gs`:0,$kl`:1"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $A")
    Test-Check '052: the earlier actions of the procedure still work: start (1), add (2), last (4), list (5), daily counts (6, 7)' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $A; UserId = 7401; Language = 'en'; Title = 'P4' })[0].Rows[0].Id -gt 0)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $A; UserId = 7401 })[0].Rows[0].UserCalls)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = 7401 })[0].Rows[0].UserFaqAnswers)" 'True/0/0'
    Test-Throws '052: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 3 } }
    Test-Throws '052: an unknown ActionId (9) throws' { Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 9 } }
    # usp_Model_Manage ActionId 6
    $ids = { param($t) (($t.Rows | ForEach-Object { $_.Id }) -join ',') }
    Test-Check '052: the picker with @ProviderIds lists the active models of those providers only, smallest first' (& $ids (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderIds = "$gem,$grok" })[0]) "$gs,$km,$gl,$kl"
    Test-Check '052: @ProviderIds with spaces, a repeat and a non-number is read leniently' (& $ids (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderIds = " $grok , $grok,x" })[0]) "$km,$kl"
    Test-Check '052: @ProviderId wins over @ProviderIds' (& $ids (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderId = $third; ProviderIds = "$gem" })[0]) "$t1"
    Test-Check '052: @AccountId with no @ProviderIds lists the models of the providers of the account usable keys (Gemini and Grok for account A)' (& $ids (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; AccountId = $A })[0]) "$gs,$km,$gl,$kl"
    Test-Check '052: an EMPTY @ProviderIds is as before: with an account its key providers, with nothing the active models of every provider' "$((& $ids (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; AccountId = $A; ProviderIds = '' })[0]))/$((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderIds = '' })[0].Rows.Count -ge 8)" "$gs,$km,$gl,$kl/True"
    Test-Check '052: @ProviderIds given together with an account: the given providers win' (& $ids (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; AccountId = $A; ProviderIds = "$third" })[0]) "$t1"
    Test-Check '052: an account with no usable key lists no models' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; AccountId = $D + 5000 })[0].Rows.Count 0
    Test-Check '052: the picker with no filter at all lists every active model' ((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6 })[0].Rows.Count -ge 8) $true
    Test-Check '052: the add, update and list actions of the procedure are unchanged' "$((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $gem })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $gem; ModelCode = 'p4-gem-small'; DisplayName = 'x' })[0].Rows[0].Id)" '2/-2'
    Test-Throws '052: ActionId 4 is still reserved' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 4 } }
    Test-Throws '052: an unknown ActionId (7) throws' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 7 } }

    # ---- 10. plan checks: 5,000 accounts and 20,000 keys, rolled back ------------------------------------------------------------------------------------
    $seed = @"
SET NOCOUNT ON;
DECLARE @gem int = $gem, @grok int = $grok, @pkGem int = $pkGem;
WITH n AS (SELECT TOP (5000) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Diocese (Id, Name) SELECT 800000 + i, N'P4 Load Diocese ' + RIGHT(N'000000' + CAST(i AS nvarchar(10)), 6) FROM n;
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, IsEnabled, AllowAllUsers) SELECT 1, Id, 1, 1 FROM dbo.Diocese WHERE Id > 800000;
-- four own keys per account: a Gemini and a Grok key (active) and two disabled history keys
INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, CipherText, MasterKeyId, Last4, Status)
SELECT a.Id, v.ProviderId, 2, v.Label, 0x0102, N'k1', N'abcd', v.Status
FROM AIAssistant.TenantAiAccount AS a CROSS JOIN (VALUES (@gem, N'gem', 1), (@grok, N'grok', 1), (@gem, N'gem old', 3), (@grok, N'grok old', 3)) AS v (ProviderId, Label, Status)
WHERE a.DioceseId > 800000;
-- every second account also has the platform Gemini key linked
INSERT INTO AIAssistant.TenantAiAccountKey (AccountId, CredentialId) SELECT a.Id, @pkGem FROM AIAssistant.TenantAiAccount AS a WHERE a.DioceseId > 800000 AND a.Id % 2 = 0;
-- budgets for every third account
INSERT INTO AIAssistant.TokenBudget (ScopeType, ScopeId, CountsKeySource, PeriodType, BalanceTokens, PeriodGrantedTokens) SELECT 1, k.Id, 1, 1, 100000, 100000 FROM AIAssistant.ApiCredential AS k WHERE k.AccountId IN (SELECT Id FROM AIAssistant.TenantAiAccount WHERE DioceseId > 800000) AND k.Label = N'gem' AND k.Id % 3 = 0;
"@
    $seedConnection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
    $seedConnection.Open()
    $seedConnection.add_InfoMessage({ param($s, $e) [void]$script:messages.Add($e.Message) })
    $tx = $seedConnection.BeginTransaction()
    try {
        $seedCmd = $seedConnection.CreateCommand(); $seedCmd.Transaction = $tx; $seedCmd.CommandTimeout = 600; $seedCmd.CommandText = $seed; [void]$seedCmd.ExecuteNonQuery()
        $counts = $seedConnection.CreateCommand(); $counts.Transaction = $tx; $counts.CommandText = "SELECT CONCAT((SELECT COUNT(1) FROM AIAssistant.TenantAiAccount), '/', (SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE AccountId IS NOT NULL))"
        $seeded = $counts.ExecuteScalar()
        Test-Check 'plan: the load is in place (accounts of the test plus 5,000, 20,000 own keys plus the test keys)' ($seeded -match '^(\d+)/(\d+)$' -and [int]$Matches[1] -ge 5000 -and [int]$Matches[2] -ge 20000) $true
        $measure = {
            param($sql, $label, $maxMs, $maxReads)
            # run 1 (no statistics, so the time is the server's): the elapsed time; run 2 (STATISTICS IO): the logical reads
            $cmd = $seedConnection.CreateCommand(); $cmd.Transaction = $tx; $cmd.CommandText = $sql; $cmd.CommandTimeout = 300
            $sw = [System.Diagnostics.Stopwatch]::StartNew()
            $reader = $cmd.ExecuteReader(); do { while ($reader.Read()) { } } while ($reader.NextResult()); $reader.Close()
            $sw.Stop()
            $script:messages.Clear()
            $io = $seedConnection.CreateCommand(); $io.Transaction = $tx; $io.CommandText = 'SET STATISTICS IO ON'; [void]$io.ExecuteNonQuery()
            $cmd2 = $seedConnection.CreateCommand(); $cmd2.Transaction = $tx; $cmd2.CommandText = $sql; $cmd2.CommandTimeout = 300
            $reader = $cmd2.ExecuteReader(); do { while ($reader.Read()) { } } while ($reader.NextResult()); $reader.Close()
            $off = $seedConnection.CreateCommand(); $off.Transaction = $tx; $off.CommandText = 'SET STATISTICS IO OFF'; [void]$off.ExecuteNonQuery()
            $reads = 0; foreach ($m in $script:messages) { foreach ($hit in [regex]::Matches($m, '(?<!lob )logical reads (\d+)')) { $reads += [int]$hit.Groups[1].Value } }
            Write-Host ("      {0}: {1} ms, {2} logical reads" -f $label, $sw.ElapsedMilliseconds, $reads)
            Test-Check "plan: $label answers in under $maxMs ms and reads under $maxReads pages" ($sw.ElapsedMilliseconds -lt $maxMs -and $reads -lt $maxReads) $true
        }
        $firstCmd = $seedConnection.CreateCommand(); $firstCmd.Transaction = $tx; $firstCmd.CommandText = "SELECT MIN(Id) FROM AIAssistant.TenantAiAccount WHERE DioceseId = 800001"
        $firstAccount = [int]$firstCmd.ExecuteScalar()
        $pageDefault = "EXEC AIAssistant.usp_TenantAccount_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20"
        $pageSorted = "EXEC AIAssistant.usp_TenantAccount_Manage @ActionId = 5, @PageNumber = 100, @PageSize = 50, @SortBy = N'TenantName', @SortDescending = 1"
        $pageSearch = "EXEC AIAssistant.usp_TenantAccount_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'P4 Load Diocese 0001'"
        $pageBlocked = "EXEC AIAssistant.usp_TenantAccount_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @StatusFilter = 3"
        & $measure $pageDefault 'the list page 1 (20 rows, no filter, the reasons of the page only)' 1500 400000
        & $measure $pageSorted 'the list page 100 sorted by name descending' 1500 400000
        & $measure $pageSearch 'the list with a name prefix search' 1500 400000
        & $measure $pageBlocked 'the list filtered by status Blocked (every account scored)' 5000 3000000
        & $measure "EXEC AIAssistant.usp_TenantAccount_Manage @ActionId = 4, @Id = $firstAccount" 'get one account (seven result sets)' 300 4000
        & $measure "EXEC AIAssistant.usp_TenantAccount_Manage @ActionId = 7, @Id = $firstAccount" 'the key list of one account (4 own keys and a link)' 200 600
        & $measure "EXEC AIAssistant.usp_Access_ResolveAccount @AccountId = $firstAccount" 'usp_Access_ResolveAccount with 4 keys per account' 200 800
        & $measure "EXEC AIAssistant.usp_Chat_Manage @ActionId = 8, @AccountId = $firstAccount" 'the chat model list' 200 800
        & $measure "EXEC AIAssistant.usp_Model_Manage @ActionId = 6, @AccountId = $firstAccount" 'the model picker of one account' 200 800
        $planCmd = $seedConnection.CreateCommand(); $planCmd.Transaction = $tx; $planCmd.CommandText = 'SET STATISTICS XML ON; EXEC AIAssistant.usp_Access_ResolveAccount @AccountId = ' + $firstAccount + '; SET STATISTICS XML OFF;'
        $plans = @(); $reader = $planCmd.ExecuteReader(); do { while ($reader.Read()) { if ($reader.FieldCount -eq 1 -and $reader.GetName(0) -like 'Microsoft SQL Server*') { $plans += $reader.GetString(0) } } } while ($reader.NextResult()); $reader.Close()
        $scanned = @()
        foreach ($p in $plans) {
            $xml = New-Object System.Xml.XmlDocument; $xml.LoadXml($p)
            foreach ($o in $xml.SelectNodes("//*[local-name()='RelOp' and (@PhysicalOp='Table Scan' or @PhysicalOp='Clustered Index Scan' or @PhysicalOp='Index Scan')]/*[local-name()='IndexScan' or local-name()='TableScan']/*[local-name()='Object']")) { $scanned += $o.GetAttribute('Table') }
        }
        Test-Check 'plan: the access resolution plans hold some plan nodes and scan neither the 20,000 row key table (ApiCredential) nor the link table' "$($plans.Count -gt 0)/$((@($scanned | Where-Object { $_ -match 'ApiCredential|TenantAiAccountKey' })).Count)" 'True/0'
    }
    finally { $tx.Rollback(); $seedConnection.Close() }
    Test-Check 'plan: the load was rolled back (no load account is left)' (Invoke-Sql "SELECT COUNT(1) FROM dbo.Diocese WHERE Id > 800000") 0
}
finally {
    # ---- clean up everything this harness created, so the other harnesses run after it ------------------------------------------------------------------
    foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                       'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { try { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") } catch { } }
    foreach ($statement in @("UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL", "DELETE FROM AIAssistant.ApiCredential", "DELETE FROM AIAssistant.TenantAiAccount",
            "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p4-%')", "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p4-%'",
            "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p4-%'", "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'",
            "DELETE FROM dbo.UserDetails WHERE Id = 7401", "DELETE FROM dbo.Diocese WHERE Id BETWEEN 7301 AND 7307")) { try { [void](Invoke-Sql $statement) } catch { } }
}

Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
$connection.Close()
if ($script:failures -gt 0) { exit 1 }
