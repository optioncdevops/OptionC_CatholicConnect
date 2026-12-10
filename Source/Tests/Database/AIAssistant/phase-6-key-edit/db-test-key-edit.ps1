# AIAssistant phase 6, EDIT THE WHOLE KEY (owner request 2026-12-10): behaviour checks of script 074 against a SCRATCH database:
#   usp_ApiCredential_Manage ActionId 8 (edit a key: the label, the key value as cipher text, the token limit and the models, one transaction) and ActionId 9 (the header of a key for the edit).
# Prepare once: a scratch database with the stub prerequisites (..phase-1db-stub-prerequisites.sql) and Source/Database/AIAssistant/001 to 072 and 074 applied (every script twice).
# Run:          powershell -NoProfile -File db-test-key-edit.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine)
# SAFETY: it refuses any database whose name does not end in "_scratch". It DELETES the AIAssistant account, key and chat rows first (like the other harnesses) and removes every provider, model, account and
#         diocese it created when it ends. All data it invents is fake (ids 7701 and above, provider and model codes starting with p6-). The cipher texts are made-up bytes, never a real key.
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
        if ($key -eq 'CipherText') { $parameter = $command.Parameters.Add('@' + $key, [System.Data.SqlDbType]::VarBinary, -1); $parameter.Value = $value } else { [void]$command.Parameters.AddWithValue('@' + $key, $value) }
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

$cipherOld = [byte[]](1..40)
$cipherNew = [byte[]](101..160)
function ConvertTo-Hex([byte[]]$bytes) { return (($bytes | ForEach-Object { $_.ToString('X2') }) -join '') }
function New-Account([int]$diocese) { return (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = $diocese; IsEnabled = 1; DefaultLanguage = 'en'; AssistantName = 'P6'; AllowAllUsers = 1; CreatedBy = 900 })[0].Rows[0].Id }
function Add-OwnKey([int]$account, [int]$provider, [string]$label) {
    return (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $account; ProviderId = $provider; Label = $label; CipherText = $cipherOld; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id
}
function Add-PlatformKey([int]$provider, [string]$label) {
    return (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $provider; Label = $label; CipherText = $cipherOld; MasterKeyId = 'k1'; Last4 = 'wxyz'; CreatedBy = 900 })[0].Rows[0].Id
}
# the edit: a full replacement of the limit and the models, plus the optional label and key value ($null = keep)
function Edit-Key([int]$id, $limit = $null, $period = $null, $ids = $null, $codes = $null, $label = $null, $cipher = $null, $master = $null, $last4 = $null) {
    return (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 8; Id = $id; TokenLimit = $limit; LimitPeriod = $period; ModelIds = $ids; NewModelCodes = $codes; Label = $label; CipherText = $cipher; MasterKeyId = $master; Last4 = $last4; UpdatedBy = 901 })[0].Rows[0].RowsAffected
}
function Set-KeyStatus([int]$id, [int]$status) { [void](Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $id; Status = $status; IsTest = 1; UpdatedBy = 900 }) }
function Get-Key([int]$id) {
    $r = (Invoke-Rows "SELECT Label, Last4, MasterKeyId, Status, CASE WHEN LastValidatedOn IS NULL THEN 'n' ELSE 'v' END AS Validated, ISNULL(KeyRef, N'-') AS KeyRef, CONVERT(varchar(400), CipherText, 2) AS Hex, UpdatedBy FROM AIAssistant.ApiCredential WHERE Id = $id").Rows[0]
    return "$($r.Label)|$($r.Last4)|$($r.MasterKeyId)|$($r.Status)|$($r.Validated)|$($r.KeyRef)|$($r.Hex)|$($r.UpdatedBy)"
}
function Get-Limit([int]$key) { $r = (Invoke-Rows "SELECT TokenLimit, LimitPeriod FROM AIAssistant.fn_ApiCredential_LimitInfo($key)").Rows[0]; return "$($r.TokenLimit)/$($r.LimitPeriod)" }
function Get-KeyModels([int]$key) { return (Invoke-Sql "SELECT STRING_AGG(CAST(ModelId AS varchar(20)), ',') WITHIN GROUP (ORDER BY ModelId) FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $key") }
function Get-EventCount([int]$key, [string]$type) { return (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $key AND EventType = N'$type'") }

# ---- clean start (rows of earlier harnesses) ---------------------------------------------------------------------------------------------------------
foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
[void](Invoke-Sql "DELETE FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p6-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p6-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p6-%'")
[void](Invoke-Sql "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p6-%'")
foreach ($id in 7701, 7702) { [void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = $id) INSERT INTO dbo.Diocese (Id, Name) VALUES ($id, N'P6 Diocese $id')") }

try {
    $mkProvider = { param($code, $name) (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = $name; Code = $code; Kind = 4; BaseUrl = "https://api.$code.example.org/v1"; CreatedBy = 900 })[0].Rows[0].Id }
    $gem = & $mkProvider 'p6-gem' 'P6 Gemini'
    $grok = & $mkProvider 'p6-grok' 'P6 Grok'
    $mkModel = { param($provider, $code, $tier) (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $provider; ModelCode = $code; DisplayName = $code; SizeTier = $tier; CreatedBy = 900 })[0].Rows[0].Id }
    $gs = & $mkModel $gem 'p6-gem-small' 1
    $gl = & $mkModel $gem 'p6-gem-large' 3
    $km = & $mkModel $grok 'p6-grok-medium' 2
    $A = New-Account 7701
    $B = New-Account 7702

    # ---- 1. ActionId 9: the header of a key, never the cipher text ----------------------------------------------------------------------------------------
    $pk = Add-PlatformKey $gem 'P6 platform one'
    $pk2 = Add-PlatformKey $gem 'P6 platform two'
    $pkOther = Add-PlatformKey $grok 'P6 platform one'
    $own = Add-OwnKey $A $gem 'P6 own one'
    $h = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 9; Id = $pk }
    Test-Check '074: ActionId 9 of a platform key: one row with Id, AccountId (NULL), ProviderId, Source 1 and the label' "$($h[0].Rows.Count)/$($h[0].Rows[0].Id -eq $pk)/$($h[0].Rows[0].AccountId -is [DBNull])/$($h[0].Rows[0].ProviderId -eq $gem)/$($h[0].Rows[0].Source)/$($h[0].Rows[0].Label)" '1/True/True/True/1/P6 platform one'
    $h2 = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 9; Id = $own }
    Test-Check '074: ActionId 9 of a client key: the account, the provider, Source 2' "$($h2[0].Rows[0].AccountId -eq $A)/$($h2[0].Rows[0].ProviderId -eq $gem)/$($h2[0].Rows[0].Source)" 'True/True/2'
    Test-Check '074: ActionId 9 returns exactly Id, AccountId, ProviderId, Source and Label (no cipher text, no key reference)' (($h2[0].Columns | ForEach-Object { $_.ColumnName }) -join ',') 'Id,AccountId,ProviderId,Source,Label'
    Test-Check '074: ActionId 9 of an unknown key returns no row' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 9; Id = 99999999 })[0].Rows.Count 0
    Test-Throws '074: an unknown ActionId still ends in an error' { Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 10 } }

    # ---- 2. the label --------------------------------------------------------------------------------------------------------------------------------------
    $before = Get-Key $pk
    Test-Check '074: a null label keeps the stored label; nothing else of the key changes but the update stamp' "$(Edit-Key $pk)/$((Get-Key $pk))" "1/${before}901"
    Test-Check '074: the edit stamps UpdatedBy with the staff user' ((Get-Key $pk).Split('|')[7]) 901
    Test-Check '074: a new label on a platform key: RowsAffected 1 and the label is stored' "$(Edit-Key $pk -label 'P6 platform renamed')/$((Get-Key $pk).Split('|')[0])" '1/P6 platform renamed'
    Test-Check '074: the label is trimmed' "$(Edit-Key $pk -label '   P6 platform trimmed   ')/$((Get-Key $pk).Split('|')[0])" '1/P6 platform trimmed'
    Test-Check '074: a blank label is refused with -5 and the label stays' "$(Edit-Key $pk -label '   ')/$((Get-Key $pk).Split('|')[0])" '-5/P6 platform trimmed'
    Test-Check '074: an empty label is refused with -5' (Edit-Key $pk -label '') -5
    Test-Check '074: a platform label another platform key of the SAME provider has is refused with -2 (the label and the key stay)' "$(Edit-Key $pk -label 'P6 platform two')/$((Get-Key $pk).Split('|')[0])" '-2/P6 platform trimmed'
    Test-Check '074: the duplicate check is case-insensitive like the unique index' (Edit-Key $pk -label 'p6 PLATFORM two') -2
    Test-Check '074: the same label on a platform key of ANOTHER provider is allowed' (Edit-Key $pkOther -label 'P6 platform trimmed') 1
    Test-Check '074: keeping the key''s own label is not a duplicate' (Edit-Key $pk2 -label 'P6 platform two') 1
    Test-Check '074: a refused duplicate label writes no audit row and no Updated event' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'ApiCredential' AND ActionName = N'Update' AND RecordId = N'$pk' AND AfterJson LIKE N'%p6 platform two%'")" 0
    $own2 = Add-OwnKey $A $grok 'P6 own one'
    Test-Check '074: a client key may take a label another client key already has (the add has no such rule)' "$(Edit-Key $own2 -label 'P6 own one')/$(Edit-Key $own -label 'P6 own one')" '1/1'
    Test-Check '074: the label of a client key is stored' "$(Edit-Key $own -label 'P6 own renamed')/$((Get-Key $own).Split('|')[0])" '1/P6 own renamed'

    # ---- 3. a new key value ----------------------------------------------------------------------------------------------------------------------------------
    $hexOld = ConvertTo-Hex $cipherOld
    $hexNew = ConvertTo-Hex $cipherNew
    Set-KeyStatus $pk 1
    Test-Check '074: setup: the platform key was tested (validated time set, Active)' ((Get-Key $pk).Split('|')[3] + '/' + (Get-Key $pk).Split('|')[4]) '1/v'
    Test-Check '074: no key value sent: the stored key, its last characters and master key id are kept and the validated time stays' "$(Edit-Key $pk -label 'P6 platform trimmed')/$((Get-Key $pk).Split('|')[1])/$((Get-Key $pk).Split('|')[2])/$((Get-Key $pk).Split('|')[4])/$((Get-Key $pk).Split('|')[6] -eq $hexOld)" '1/wxyz/k1/v/True'
    Test-Check '074: no key value sent: no KeyReplaced event' (Get-EventCount $pk 'KeyReplaced') 0
    Test-Check '074: a new key value replaces the cipher text, the last characters and the master key id' "$(Edit-Key $pk -cipher $cipherNew -master 'k2' -last4 'NEW4')/$((Get-Key $pk).Split('|')[1])/$((Get-Key $pk).Split('|')[2])/$((Get-Key $pk).Split('|')[6] -eq $hexNew)" '1/NEW4/k2/True'
    Test-Check '074: a replaced key is untested: the validated time is cleared' ((Get-Key $pk).Split('|')[4]) 'n'
    Test-Check '074: a replaced key writes one KeyReplaced event and the Updated events' "$(Get-EventCount $pk 'KeyReplaced')/$((Get-EventCount $pk 'Updated') -ge 3)" '1/True'
    Test-Check '074: the key event details never hold the cipher text or the last characters' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $pk AND (Detail LIKE N'%$hexNew%' OR Detail LIKE N'%NEW4%')") 0
    Test-Check '074: the audit rows hold no cipher text column and no cipher bytes (they show the last characters like the add does)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE RecordId = N'$pk' AND (BeforeJson LIKE N'%Cipher%' OR AfterJson LIKE N'%Cipher%' OR AfterJson LIKE N'%$hexNew%' OR AfterJson LIKE N'%MasterKey%')") 0
    Test-Check '074: the audit row of the replacement shows the old and the new last characters' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE RecordId = N'$pk' AND TableName = N'ApiCredential' AND BeforeJson LIKE N'%wxyz%' AND AfterJson LIKE N'%NEW4%'")" 1
    Set-KeyStatus $pk 2
    Test-Check '074: setup: the key was tested and failed (Invalid, validated time set)' ((Get-Key $pk).Split('|')[3] + '/' + (Get-Key $pk).Split('|')[4]) '2/v'
    Test-Check '074: replacing an INVALID key makes it Active again' "$(Edit-Key $pk -cipher $cipherOld -master 'k1' -last4 'back')/$((Get-Key $pk).Split('|')[3])/$((Get-Key $pk).Split('|')[4])" '1/1/n'
    Set-KeyStatus $pk 2
    Test-Check '074: an INVALID key edited WITHOUT a new key value stays Invalid (only a new key heals it)' "$(Edit-Key $pk -label 'P6 platform trimmed')/$((Get-Key $pk).Split('|')[3])" '1/2'
    Set-KeyStatus $pk 3
    Test-Check '074: replacing a DISABLED key keeps it Disabled' "$(Edit-Key $pk -cipher $cipherNew -master 'k2' -last4 'dis4')/$((Get-Key $pk).Split('|')[3])/$((Get-Key $pk).Split('|')[4])" '1/3/n'
    Test-Check '074: an own key: a new key value is stored, Invalid -> Active, the account keeps one active key per provider' "$(Set-KeyStatus $own 2)$(Edit-Key $own -cipher $cipherNew -master 'k2' -last4 'own4')/$((Get-Key $own).Split('|')[3])/$((Get-Key $own).Split('|')[1])/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE AccountId = $A AND ProviderId = $gem AND Source = 2 AND Status IN (1, 2)")" '1/1/own4/1'
    Test-Check '074: replacing an own key does not touch the account''s key of another provider' ((Get-Key $own2).Split('|')[3]) 1
    $bad = Get-Key $pk2
    Test-Check '074: a key value without its last characters is refused with -6 and nothing is written' "$(Edit-Key $pk2 -cipher $cipherNew -master 'k2')/$(Get-Key $pk2)" "-6/$bad"
    Test-Check '074: a key value without its master key id is refused with -6' (Edit-Key $pk2 -cipher $cipherNew -last4 'abcd') -6
    Test-Check '074: an empty key value is refused with -6' (Edit-Key $pk2 -cipher ([byte[]]@()) -master 'k2' -last4 'abcd') -6
    Test-Check '074: an unknown key: RowsAffected 0 (also with a key value)' "$(Edit-Key 99999999 -label 'x')/$(Edit-Key 99999999 -cipher $cipherNew -master 'k2' -last4 'abcd')" '0/0'

    # ---- 4. one transaction: the key value, the label, the limit and the models together -------------------------------------------------------------------
    $pk3 = Add-PlatformKey $gem 'P6 platform three'
    $limitBefore = Get-Limit $pk3
    $snap = Get-Key $pk3
    Test-Check '074: a new key value with a model of ANOTHER provider is refused with -3: the key value and the label stay' "$(Edit-Key $pk3 -label 'P6 should not apply' -cipher $cipherNew -master 'k2' -last4 'zzzz' -ids "$km")/$(Get-Key $pk3)" "-3/$snap"
    Test-Check '074: an invalid limit with a new key value is refused with -4: the key value stays' "$(Edit-Key $pk3 -limit -5 -period 1 -cipher $cipherNew -master 'k2' -last4 'zzzz')/$(Get-Key $pk3)" "-4/$snap"
    Test-Check '074: a duplicate platform label with a new key value is refused with -2: the key value and the limit stay' "$(Edit-Key $pk3 -limit 9000 -period 1 -label 'P6 platform two' -cipher $cipherNew -master 'k2' -last4 'zzzz')/$(Get-Key $pk3)/$(Get-Limit $pk3)" "-2/$snap/$limitBefore"
    Test-Check '074: the refused edits wrote no audit row and no KeyReplaced event' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE RecordId = N'$pk3' AND ActionName = N'Update'")/$(Get-EventCount $pk3 'KeyReplaced')" '0/0'
    Test-Check '074: all four together: label, key value, limit and models are saved in one call' "$(Edit-Key $pk3 -limit 40000 -period 2 -ids "$gs,$gl" -codes 'p6-gem-edit' -label 'P6 platform all' -cipher $cipherNew -master 'k2' -last4 'all4')/$((Get-Key $pk3).Split('|')[0])/$((Get-Key $pk3).Split('|')[1])/$(Get-Limit $pk3)/$((Get-KeyModels $pk3).Split(',').Count)" '1/P6 platform all/all4/40000/2/3'
    Test-Check '074: the limit and the models are still a full replacement: an edit with none removes the limit and the model rows (the label and key stay)' "$(Edit-Key $pk3 -label 'P6 platform all')/$(Get-Limit $pk3)/$(Get-KeyModels $pk3)/$((Get-Key $pk3).Split('|')[1])" '1////all4'
    Test-Check '074: the edit is one audit row and one Updated event per call' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE RecordId = N'$pk3' AND TableName = N'ApiCredential' AND ActionName = N'Update'")/$(Get-EventCount $pk3 'Updated')" '2/2'

    # ---- 5. a platform key that was only a name (KeyRef) becomes a stored key ------------------------------------------------------------------------------------
    [void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CreatedBy) VALUES (NULL, $gem, 1, N'P6 by name', N'P6_REF', 900)")
    $byName = Invoke-Sql "SELECT Id FROM AIAssistant.ApiCredential WHERE Label = N'P6 by name'"
    Test-Check '074: a by-name platform key: a label edit keeps its KeyRef and has no key value' "$(Edit-Key $byName -label 'P6 by name renamed')/$((Get-Key $byName).Split('|')[5])" '1/P6_REF'
    Test-Check '074: a by-name platform key with a new key value becomes a stored key (KeyRef NULL, cipher text, master key id and last characters set: the check constraint holds)' "$(Edit-Key $byName -cipher $cipherNew -master 'k1' -last4 'nam4')/$((Get-Key $byName).Split('|')[5])/$((Get-Key $byName).Split('|')[6] -eq $hexNew)/$((Get-Key $byName).Split('|')[1])" '1/-/True/nam4'

    # ---- 6. the rest of the add contract is not changed -------------------------------------------------------------------------------------------------------------
    Test-Check '074: adding a platform key with a label that exists for the provider is still refused with Id -2' (Add-PlatformKey $gem 'P6 platform two') -2
    Test-Check '074: usp_CustomerKey_Add still answers -1 for an unknown account' (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = 999999; ProviderId = $gem; Label = 'x'; CipherText = $cipherOld; MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id -1
    Test-Check '074: the lists still return no cipher text column' "$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; PageNumber = 1; PageSize = 50 })[0].Columns.Contains('CipherText'))/$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 5 })[0].Columns.Contains('CipherText'))" 'False/False'
    Test-Check '074: ActionId 4 (the read for the service) is unchanged and still returns the cipher text of a stored key' "$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = $own })[0].Columns.Contains('CipherText'))" 'True'
}
finally {
    # ---- clean up everything this harness created -------------------------------------------------------------------------------------------------------------
    foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess', 'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
    [void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p6-%')")
    [void](Invoke-Sql "DELETE FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p6-%')")
    [void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p6-%'")
    [void](Invoke-Sql "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p6-%'")
    [void](Invoke-Sql "DELETE FROM dbo.Diocese WHERE Id IN (7701, 7702)")
    $connection.Close()
}

Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failures"
if ($script:failures -gt 0) { exit 1 }
