# AIAssistant phase 3, any provider and the models of a customer (owner decisions 2026-12-08): behaviour checks of scripts 039 to 046 against a SCRATCH database:
#   039 the providers xai and groq and HasAdapter 1 for the kinds 2, 3 and 4          040 usp_Provider_Manage ActionId 1 (staff add an OpenAI compatible provider)
#   041 Model.SizeTier, usp_Model_Manage (SizeTier on add, update and list; ActionId 6, the model picker)
#   042 AIAssistant.TenantAiAccountModel and AIAssistant.fn_AccountModel_Allowed (the allowed-model rule: all / subset / default / other provider / key restriction / inactive)
#   043 usp_TenantAccount_Manage with @ModelIds and @DefaultModelId (insert, update, get: the new refusals, the atomic save, the stale flag)
#   044 usp_Access_Resolve (@RequestedModelId) and usp_Access_ResolveAccount (AllowedModelCount, RequestedModelAllowed, the model name and size)
#   045 usp_Chat_Manage ActionId 8 (the models a chat user can pick)                    046 the platform key with cipher text (CK_ApiCredential_Value, usp_ApiCredential_Manage ActionId 7)
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 072 with   sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aiassistant_scratch -i <script>
#                (every script twice; on aiadmin_scratch the scripts 001 to 015, 019 to 025, 029, 035, 036 and 039 to 046 are enough: this harness needs 002 to 012, 015, 020 to 022 and 039 to 046).
# Run:           powershell -NoProfile -File db-test-models.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine; run db-test-chat.ps1 FIRST on a fresh database, as the README says)
# SAFETY: it refuses any database whose name does not end in "_scratch". It DELETES the AIAssistant account, key and chat rows first (like db-test-chat.ps1) and removes every provider, model, account and stub row it
#         created when it ends, so the other harnesses run after it. All data it invents is fake (ids 7001 and above, provider and model codes starting with p3-).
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

# the ids of the allowed models of an account and key, in the order of the rule's default flag then size: "id*" marks the default
function Get-Allowed([int]$account, [int]$credential) {
    $rows = (Invoke-Rows "SELECT ModelId, IsDefault, SizeTier FROM AIAssistant.fn_AccountModel_Allowed($account, $credential) ORDER BY CASE WHEN SizeTier IS NULL THEN 255 ELSE SizeTier END, ModelId").Rows
    return (($rows | ForEach-Object { if ($_.IsDefault) { "$($_.ModelId)*" } else { "$($_.ModelId)" } }) -join ',')
}

# ---- clean start (rows of earlier harnesses) ---------------------------------------------------------------------------------------------------------
foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                   'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") }
[void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL")
[void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredential")
[void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccount")
[void](Invoke-Sql "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p3-%')")
[void](Invoke-Sql "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p3-%'")
[void](Invoke-Sql "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p3-%'")
[void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")
# stub rows: two dioceses, a parish and the users that use the chat
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = 7001) INSERT INTO dbo.Diocese (Id, Name) VALUES (7001, N'P3 Diocese One'); IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = 7002) INSERT INTO dbo.Diocese (Id, Name) VALUES (7002, N'P3 Diocese Two');")
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = 7011) INSERT INTO dbo.Parish (Id, DioceseId, Name) VALUES (7011, 7001, N'P3 Parish');")
[void](Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = 7101) INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId) VALUES (7101, 7001, NULL, N'p3-user1@example.invalid', N'P3', N'User One', 1); IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = 7102) INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId) VALUES (7102, 7002, NULL, N'p3-user2@example.invalid', N'P3', N'User Two', 1);")

try {
    $anthropic = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Provider WHERE Code = N'anthropic'")
    $haiku = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-haiku-5-5'")
    $sonnet = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-sonnet-5-5'")
    $opus = [int](Invoke-Sql "SELECT Id FROM AIAssistant.Model WHERE ModelCode = N'claude-opus-5-5'")

    # ---- 1. script 039: the providers and HasAdapter --------------------------------------------------------------------------------------------------
    $xai = Invoke-Rows "SELECT Kind, BaseUrl, HasAdapter, IsActive, Name FROM AIAssistant.Provider WHERE Code = N'xai'"
    $groq = Invoke-Rows "SELECT Kind, BaseUrl, HasAdapter, IsActive, Name FROM AIAssistant.Provider WHERE Code = N'groq'"
    Test-Check '039: xai exists as an OpenAI compatible provider with the xAI base URL' "$($xai.Rows.Count)/$($xai.Rows[0].Kind)/$($xai.Rows[0].BaseUrl)/$($xai.Rows[0].Name)" '1/4/https://api.x.ai/v1/xAI Grok'
    Test-Check '039: groq exists as an OpenAI compatible provider with the Groq base URL' "$($groq.Rows.Count)/$($groq.Rows[0].Kind)/$($groq.Rows[0].BaseUrl)/$($groq.Rows[0].Name)" '1/4/https://api.groq.com/openai/v1/Groq'
    Test-Check '039: both seeded providers are active with an adapter' "$($xai.Rows[0].HasAdapter)/$($xai.Rows[0].IsActive)/$($groq.Rows[0].HasAdapter)/$($groq.Rows[0].IsActive)" 'True/True/True/True'
    Test-Check '039: every provider of the kinds 2, 3 and 4 has an adapter' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Provider WHERE Kind IN (2, 3, 4) AND HasAdapter = 0") 0
    Test-Check '039: the original four providers are still there, one provider per code' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Provider WHERE Code IN (N'anthropic', N'openai', N'gemini', N'openai-compatible', N'xai', N'groq')") 6
    Test-Check '039/072: xai and groq have no price and, since script 072, exactly the three seeded models each' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model AS m INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId WHERE p.Code IN (N'xai', N'groq')")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT m.Id FROM AIAssistant.Model AS m INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId WHERE p.Code IN (N'xai', N'groq'))")" '6/0'
    # ---- 072: the default models of the seeded providers (insert only, re-runnable, never overwrites staff edits) ----
    $seedPerProvider = Invoke-Sql "SELECT STRING_AGG(CONCAT(c.Code, '=', c.N), ',') WITHIN GROUP (ORDER BY c.Code) FROM (SELECT p.Code, COUNT(m.Id) AS N FROM AIAssistant.Provider AS p LEFT JOIN AIAssistant.Model AS m ON m.ProviderId = p.Id WHERE p.Code IN (N'anthropic', N'openai', N'gemini', N'openai-compatible', N'xai', N'groq') GROUP BY p.Code) AS c"
    Test-Check '072: models per seeded provider (Anthropic 3 + Fable, OpenAI 4, Gemini 3, xAI 3, Groq 3, OpenAI Compatible none)' $seedPerProvider 'anthropic=4,gemini=3,groq=3,openai=4,openai-compatible=0,xai=3'
    Test-Check '072: the exact codes and sizes of the seed' (Invoke-Sql "SELECT STRING_AGG(CONCAT(p.Code, ':', m.ModelCode, ':', m.SizeTier), ',') WITHIN GROUP (ORDER BY p.Code, m.ModelCode) FROM AIAssistant.Model AS m INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId WHERE m.CreatedBy IS NULL AND p.Code IN (N'anthropic', N'openai', N'gemini', N'xai', N'groq') AND m.ModelCode NOT LIKE N'p3-%'") 'anthropic:claude-fable-5-2:3,anthropic:claude-haiku-5-5:1,anthropic:claude-opus-5-5:3,anthropic:claude-sonnet-5-5:2,gemini:gemini-2.5-flash:2,gemini:gemini-2.5-flash-lite:1,gemini:gemini-2.5-pro:3,groq:llama-3.1-8b-instant:1,groq:llama-3.3-70b-versatile:2,groq:openai/gpt-oss-120b:3,openai:gpt-4.1:3,openai:gpt-4.1-mini:1,openai:gpt-4o:2,openai:gpt-4o-mini:1,xai:grok-3:2,xai:grok-3-mini:1,xai:grok-4:3'
    Test-Check '072: every seeded model is active and Untested (ToolChatStatus 0), none of the models added by 072 has a price or a token weight of its own' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE CreatedBy IS NULL AND ModelCode NOT LIKE N'p3-%' AND (IsActive = 0 OR ToolChatStatus <> 0)")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ModelPrice WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE CreatedBy IS NULL AND ModelCode NOT LIKE N'p3-%' AND ModelCode NOT IN (N'claude-haiku-5-5', N'claude-sonnet-5-5', N'claude-opus-5-5'))")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE CreatedBy IS NULL AND ModelCode NOT LIKE N'p3-%' AND ModelCode NOT IN (N'claude-haiku-5-5', N'claude-sonnet-5-5', N'claude-opus-5-5'))")" '0/0/0'
    Test-Check '072: the limits obey CK_Model_Limits and no seeded model is marked as a default (the default is the setting DefaultModelCode)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE ModelCode IN (N'gpt-4o', N'openai/gpt-oss-120b', N'gemini-2.5-pro') AND ContextWindow > 0 AND MaxOutputTokens <= ContextWindow")/$(Invoke-Sql "SELECT SettingValue FROM AIAssistant.Setting WHERE SettingKey = N'DefaultModelCode'")" '3/claude-haiku-5-5'
    $gptOssId = Invoke-Sql "SELECT m.Id FROM AIAssistant.Model AS m INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId WHERE p.Code = N'groq' AND m.ModelCode = N'openai/gpt-oss-120b'"
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET DisplayName = N'Staff renamed', SizeTier = 1, ContextWindow = 4242, MaxOutputTokens = 1000, IsActive = 0 WHERE Id = $gptOssId")
    $seedFile = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant\072_AIAssistant_Model_Seed.sql'
    $modelsBefore072 = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model"
    & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $seedFile | Out-Null
    Test-Check '072: running the seed again inserts nothing and never overwrites a row staff edited (name, size, limit, inactive)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model")/$(Invoke-Sql "SELECT CONCAT(DisplayName, '/', SizeTier, '/', ContextWindow, '/', IsActive) FROM AIAssistant.Model WHERE Id = $gptOssId")" "$modelsBefore072/Staff renamed/1/4242/0"
    [void](Invoke-Sql "UPDATE AIAssistant.Model SET DisplayName = N'GPT-OSS 120B', SizeTier = 3, ContextWindow = 131072, MaxOutputTokens = 65536, IsActive = 1 WHERE Id = $gptOssId")
    Test-Check '072: the codes pass the model-code pattern of the API (the slash of openai/gpt-oss-120b is allowed)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Model WHERE CreatedBy IS NULL AND ModelCode NOT LIKE N'p3-%' AND (ModelCode COLLATE Latin1_General_BIN2 NOT LIKE N'[A-Za-z0-9]%' OR ModelCode COLLATE Latin1_General_BIN2 LIKE N'%[^-A-Za-z0-9._:/]%')") 0

    # ---- 2. script 040: staff add an OpenAI compatible provider -----------------------------------------------------------------------------------------
    $version0 = [int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")
    $pMain = (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = '  P3 Main  '; Code = 'p3-main'; Kind = 4; BaseUrl = 'https://api.p3main.example.org/v1'; CreatedBy = 900 })[0].Rows[0].Id
    $pOther = (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = 'P3 Other'; Code = 'p3-other'; Kind = 4; BaseUrl = 'https://api.p3other.example.org/v1'; CreatedBy = 900 })[0].Rows[0].Id
    Test-Check '040: add a provider returns a new id' ($pMain -gt 0 -and $pOther -gt $pMain) $true
    $row = (Invoke-Rows "SELECT Code, Name, Kind, BaseUrl, HasAdapter, IsActive, CreatedBy FROM AIAssistant.Provider WHERE Id = $pMain").Rows[0]
    Test-Check '040: the new provider is kind 4, trimmed name, https base URL, adapter and active, created by the caller' "$($row.Code)/$($row.Name)/$($row.Kind)/$($row.BaseUrl)/$($row.HasAdapter)/$($row.IsActive)/$($row.CreatedBy)" 'p3-main/P3 Main/4/https://api.p3main.example.org/v1/True/True/900'
    Test-Check '040: the add wrote an audit row and bumped the config version twice (two adds)' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'Provider' AND ActionName = N'Insert'")/$([int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") - $version0)" '2/2'
    Test-Check '040: a duplicate code answers -1 and adds nothing' "$((Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = 'Again'; Code = 'p3-main'; Kind = 4; BaseUrl = 'https://x.example.org/v1' })[0].Rows[0].Id)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Provider WHERE Code = N'p3-main'")" '-1/1'
    Test-Check '040: a code that exists in another case is a duplicate too' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = 'Upper'; Code = 'xai'; Kind = 4; BaseUrl = 'https://x.example.org/v1' })[0].Rows[0].Id -1
    $providerCount = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Provider")
    $bad = @(
        @{ n = 'a kind other than 4'; p = @{ Name = 'N'; Code = 'p3-bad'; Kind = 1; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'no kind'; p = @{ Name = 'N'; Code = 'p3-bad'; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'an upper case code'; p = @{ Name = 'N'; Code = 'P3-Bad'; Kind = 4; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'a code with a space'; p = @{ Name = 'N'; Code = 'p3 bad'; Kind = 4; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'a code with an underscore'; p = @{ Name = 'N'; Code = 'p3_bad'; Kind = 4; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'an empty code'; p = @{ Name = 'N'; Code = ''; Kind = 4; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'a blank name'; p = @{ Name = '   '; Code = 'p3-bad'; Kind = 4; BaseUrl = 'https://x.example.org/v1' } },
        @{ n = 'an http base URL'; p = @{ Name = 'N'; Code = 'p3-bad'; Kind = 4; BaseUrl = 'http://x.example.org/v1' } },
        @{ n = 'no base URL'; p = @{ Name = 'N'; Code = 'p3-bad'; Kind = 4 } },
        @{ n = 'a base URL that is only the scheme'; p = @{ Name = 'N'; Code = 'p3-bad'; Kind = 4; BaseUrl = 'https://' } }
    )
    foreach ($case in $bad) {
        $p = @{ ActionId = 1 }; foreach ($k in $case.p.Keys) { $p[$k] = $case.p[$k] }
        Test-Check "040: $($case.n) answers -2" (Invoke-Proc 'AIAssistant.usp_Provider_Manage' $p)[0].Rows[0].Id -2
    }
    Test-Check '040: no refused add left a row' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Provider") $providerCount
    Test-Check '040: the catalogue lists the new providers with their counts' ((Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 5 })[0].Rows | Where-Object { $_.Code -eq 'p3-main' }).ModelCount 0
    Test-Check '040: update (ActionId 2) is unchanged: it renames and switches off' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 2; Id = $pOther; Name = 'P3 Other Renamed'; BaseUrl = 'https://api.p3other.example.org/v1'; IsActive = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected 1
    Test-Check '040: get one (ActionId 4) is unchanged' (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 4; Id = $pOther })[0].Rows[0].Name 'P3 Other Renamed'
    Test-Throws '040: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 3 } }
    Test-Throws '040: an unknown ActionId (6) throws' { Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 6 } }

    # ---- 3. script 041: the size of a model and the model picker --------------------------------------------------------------------------------------
    Test-Check '041: the Claude models are Haiku 1, Sonnet 2, Opus 3' "$(Invoke-Sql "SELECT SizeTier FROM AIAssistant.Model WHERE Id = $haiku")/$(Invoke-Sql "SELECT SizeTier FROM AIAssistant.Model WHERE Id = $sonnet")/$(Invoke-Sql "SELECT SizeTier FROM AIAssistant.Model WHERE Id = $opus")" '1/2/3'
    Test-Throws '041: CK_Model_SizeTier refuses 4' { Invoke-Sql "UPDATE AIAssistant.Model SET SizeTier = 4 WHERE Id = $haiku" }
    Test-Throws '041: CK_Model_SizeTier refuses 0' { Invoke-Sql "UPDATE AIAssistant.Model SET SizeTier = 0 WHERE Id = $haiku" }
    $m = @{}
    foreach ($spec in @(@('small', 1), @('medium', 2), @('large', 3), @('none', $null), @('gone', 1))) {
        $m[$spec[0]] = (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $pMain; ModelCode = "p3-$($spec[0])"; DisplayName = "P3 $($spec[0])"; SizeTier = $spec[1]; CreatedBy = 900 })[0].Rows[0].Id
    }
    Test-Check '041: add a model with a size and without one' "$(Invoke-Sql "SELECT SizeTier FROM AIAssistant.Model WHERE Id = $($m['large'])")/$(Invoke-Sql "SELECT ISNULL(CAST(SizeTier AS varchar(10)), 'null') FROM AIAssistant.Model WHERE Id = $($m['none'])")" '3/null'
    Test-Check '041: the audit row of an add holds the size' ((Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'Model' AND AfterJson LIKE N'%SizeTier%'") -ge 4) $true
    Test-Check '041: update changes the size' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 2; Id = $m['none']; DisplayName = 'P3 none'; SizeTier = 2; IsActive = 1; UpdatedBy = 900 })[0].Rows[0].RowsAffected 1
    Test-Check '041: the new size is stored' (Invoke-Sql "SELECT SizeTier FROM AIAssistant.Model WHERE Id = $($m['none'])") 2
    [void](Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 2; Id = $m['none']; DisplayName = 'P3 none'; IsActive = 1; UpdatedBy = 900 })
    Test-Check '041: an update with no size clears it (like the limits)' (Invoke-Sql "SELECT ISNULL(CAST(SizeTier AS varchar(10)), 'null') FROM AIAssistant.Model WHERE Id = $($m['none'])") 'null'
    [void](Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 2; Id = $m['gone']; DisplayName = 'P3 gone'; SizeTier = 1; IsActive = 0; UpdatedBy = 900 })
    $list = (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 5; ProviderId = $pMain })[0]
    Test-Check '041: the list returns the size column' (($list.Rows | Where-Object { $_.Id -eq $m['large'] }).SizeTier) 3
    Test-Check '041: the list returns every model of the provider, active first' "$($list.Rows.Count)/$($list.Rows[$list.Rows.Count - 1].Id -eq $m['gone'])" '5/True'
    Test-Check '041: a duplicate model code still answers -2 and a missing provider -1' "$((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $pMain; ModelCode = 'p3-small'; DisplayName = 'x' })[0].Rows[0].Id)/$((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = 999999; ModelCode = 'p3-x'; DisplayName = 'x' })[0].Rows[0].Id)" '-2/-1'
    Test-Throws '041: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 3 } }
    Test-Throws '041: ActionId 4 is still reserved' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 4 } }
    Test-Throws '041: an unknown ActionId (7) throws' { Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 7 } }
    $picker = (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderId = $pMain })[0]
    $expectedPicker = "$($m['small']),$($m['medium']),$($m['large']),$($m['none'])"
    Test-Check '041: the picker (ProviderId) lists the active models ordered by size, the unclassified one last, no inactive model' (($picker.Rows | ForEach-Object { $_.Id }) -join ',') $expectedPicker
    Test-Check '041: the picker row has Id, DisplayName, ModelCode, SizeTier and ProviderId' ((@('Id', 'DisplayName', 'ModelCode', 'SizeTier', 'ProviderId') | Where-Object { $picker.Columns.Contains($_) }).Count) 5
    Test-Check '041: the picker of the Anthropic provider lists its three Claude models smallest first' (((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderId = $anthropic })[0].Rows | Where-Object { $_.ModelCode -in 'claude-haiku-5-5', 'claude-sonnet-5-5', 'claude-opus-5-5' } | ForEach-Object { $_.Id }) -join ',') "$haiku,$sonnet,$opus"
    Test-Check '041: the picker with no filter lists the active models of every provider' ((Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6 })[0].Rows.Count -ge 7) $true
    Test-Check '041: the picker of an unknown provider is empty' (Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 6; ProviderId = 999999 })[0].Rows.Count 0

    # ---- 4. script 042: the allowed-model rule -----------------------------------------------------------------------------------------------------------
    # accounts: A (diocese 7001, client key of provider P3 Main), B (diocese 7002, platform key of Anthropic)
    $accA = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7001; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'Ana'; KeyMode = 2; AllowAllUsers = 1; CreatedBy = 900 })[0].Rows[0].Id
    $keyA = (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $accA; ProviderId = $pMain; Label = 'P3 client'; CipherText = [byte[]](1..40); MasterKeyId = 'k1'; Last4 = 'abcd'; CreatedBy = 900 })[0].Rows[0].Id
    Test-Check '042: the table and the function exist' "$(Invoke-Sql "SELECT COUNT(1) FROM sys.tables WHERE name = N'TenantAiAccountModel'")/$(Invoke-Sql "SELECT COUNT(1) FROM sys.objects WHERE name = N'fn_AccountModel_Allowed' AND type = 'IF'")" '1/1'
    Test-Check '042: the indexes exist (PK, the model index and the unique default)' (Invoke-Sql "SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.TenantAiAccountModel') AND name IN (N'PK_TenantAiAccountModel', N'IX_TenantAiAccountModel_ModelId', N'UX_TenantAiAccountModel_Default')") 3
    # "none" is classified as NULL: the rule picks the smallest size, unclassified last
    Test-Check '042: no stored rows = ALL active models of the key provider; the default is the smallest size (the setting names a Claude model, not in this provider)' (Get-Allowed $accA $keyA) "$($m['small'])*,$($m['medium']),$($m['large']),$($m['none'])"
    [void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'p3-medium' WHERE SettingKey = N'DefaultModelCode'")
    Test-Check '042: the setting DefaultModelCode wins when it is in the set and no default is marked' (Get-Allowed $accA $keyA) "$($m['small']),$($m['medium'])*,$($m['large']),$($m['none'])"
    [void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($accA, $($m['small']), 0), ($accA, $($m['large']), 0)")
    Test-Check '042: stored rows = only those models; none marked: the smallest size is the default' (Get-Allowed $accA $keyA) "$($m['small'])*,$($m['large'])"
    [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccountModel SET IsDefault = 1 WHERE AccountId = $accA AND ModelId = $($m['large'])")
    Test-Check '042: the marked default wins over the size' (Get-Allowed $accA $keyA) "$($m['small']),$($m['large'])*"
    [void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'p3-small' WHERE SettingKey = N'DefaultModelCode'")
    Test-Check '042: the marked default also wins over the setting' (Get-Allowed $accA $keyA) "$($m['small']),$($m['large'])*"
    [void](Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'")
    Test-Throws '042: at most ONE default per account (the filtered unique index)' { Invoke-Sql "UPDATE AIAssistant.TenantAiAccountModel SET IsDefault = 1 WHERE AccountId = $accA" }
    Test-Throws '042: a row needs an existing account' { Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES (999999, $($m['small']))" }
    Test-Throws '042: a row needs an existing model' { Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, 999999)" }
    Test-Throws '042: a model is stored once per account (the primary key)' { Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, $($m['small']))" }
    # the key's own restriction still applies as an extra filter
    [void](Invoke-Sql "INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId) VALUES ($keyA, $($m['large'])), ($keyA, $($m['medium']))")
    Test-Check '042: the key restriction intersects the account rows: {large, medium} and {small, large} give {large}' (Get-Allowed $accA $keyA) "$($m['large'])*"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")
    Test-Check '042: with no account rows the key restriction alone applies' (Get-Allowed $accA $keyA) "$($m['medium'])*,$($m['large'])"
    [void](Invoke-Sql "DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = $keyA")
    # an inactive model is never allowed; a restriction whose models are ALL inactive keeps the restriction (nothing allowed)
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, $($m['gone']))")
    Test-Check '042: a restriction to an inactive model allows nothing (staff must notice)' (Get-Allowed $accA $keyA) ''
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, $($m['small']))")
    Test-Check '042: an inactive model in the rows is skipped, the active ones stay' (Get-Allowed $accA $keyA) "$($m['small'])*"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")
    # a model of ANOTHER provider is never allowed; stale rows do not break the chat
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, $haiku), ($accA, $sonnet)")
    Test-Check '042: rows that are all of another provider are stale: they do not match and the account is "all" again for the key provider' (Get-Allowed $accA $keyA) "$($m['small'])*,$($m['medium']),$($m['large']),$($m['none'])"
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, $($m['medium']))")
    Test-Check '042: rows of both providers: only the one of the key provider counts' (Get-Allowed $accA $keyA) "$($m['medium'])*"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")
    Test-Check '042: an unknown key gives an empty set' (Get-Allowed $accA 999999) ''
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 0 WHERE Id = $pMain")
    Test-Check '042: an inactive provider gives an empty set' (Get-Allowed $accA $keyA) ''
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 1 WHERE Id = $pMain")

    # ---- 5. script 043: usp_TenantAccount_Manage with the models ---------------------------------------------------------------------------------------
    $platformMain = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; ProviderId = $anthropic; Source = 1; Label = 'P3 platform ref'; KeyRef = 'p3-platform-ref'; CreatedBy = 900 })[0].Rows[0].Id
    function Save-Account([int]$id, [hashtable]$over) {
        $p = @{ ActionId = 2; Id = $id; IsEnabled = 1; ApplyToChildParishes = 1; DefaultLanguage = 'en'; AssistantName = 'Ana'; KeyMode = 2; FallbackToPlatform = 0; AllowAllUsers = 1; PlatformCredentialId = $null; UpdatedBy = 900 }
        foreach ($k in $over.Keys) { $p[$k] = $over[$k] }
        return Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' $p
    }
    Test-Check '043: an update with no @ModelIds leaves the models as they are (an old caller changes nothing)' (Save-Account $accA @{})[0].Rows[0].RowsAffected 1
    Test-Check '043: ... and stored no rows (account A stays "all")' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA") 0
    Test-Check '043: update with a subset and a default stores exactly those rows with the flag' "$((Save-Account $accA @{ ModelIds = "$($m['small']),$($m['large'])"; DefaultModelId = $m['large'] })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT STRING_AGG(CONCAT(ModelId, ':', IsDefault), ',') WITHIN GROUP (ORDER BY ModelId) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")" "1/$($m['small']):0,$($m['large']):1"
    Test-Check '043: the change wrote a Models changed event and an audit row with the ids' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $accA AND EventType = N'Models changed'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'TenantAiAccountModel' AND RecordId = N'$accA' AND AfterJson LIKE N'%ModelId%'")" '1/1'
    [void](Save-Account $accA @{ ModelIds = "$($m['small']),$($m['large'])"; DefaultModelId = $m['large'] })
    Test-Check '043: saving the same models again writes no new models event' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $accA AND EventType = N'Models changed'") 1
    Test-Check '043: ids with spaces, a repeat and a non-number are read leniently (the API sends clean numbers)' "$((Save-Account $accA @{ ModelIds = " $($m['medium']) , $($m['medium']),x"; DefaultModelId = $null })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT STRING_AGG(CAST(ModelId AS varchar(10)), ',') FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")" "1/$($m['medium'])"
    $before = (Invoke-Rows "SELECT AssistantName FROM AIAssistant.TenantAiAccount WHERE Id = $accA").Rows[0].AssistantName
    Test-Check '043: an unknown model answers -2 and changes NOTHING (the account is not saved either: one transaction)' "$((Save-Account $accA @{ ModelIds = '999999'; AssistantName = 'Changed' })[0].Rows[0].RowsAffected)/$((Invoke-Rows "SELECT AssistantName FROM AIAssistant.TenantAiAccount WHERE Id = $accA").Rows[0].AssistantName)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")" "-2/$before/1"
    Test-Check '043: an inactive model answers -2' (Save-Account $accA @{ ModelIds = "$($m['gone'])" })[0].Rows[0].RowsAffected -2
    Test-Check '043: a model of another provider than the key (the client key is P3 Main) answers -3' (Save-Account $accA @{ ModelIds = "$haiku" })[0].Rows[0].RowsAffected -3
    Test-Check '043: a default outside the chosen models answers -4' (Save-Account $accA @{ ModelIds = "$($m['small'])"; DefaultModelId = $m['large'] })[0].Rows[0].RowsAffected -4
    Test-Check '043: a default with an empty list answers -4' (Save-Account $accA @{ ModelIds = ''; DefaultModelId = $m['large'] })[0].Rows[0].RowsAffected -4
    Test-Check '043: after the refusals the stored models are unchanged' (Invoke-Sql "SELECT STRING_AGG(CAST(ModelId AS varchar(10)), ',') FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA") $m['medium']
    Test-Check '043: an empty list means ALL: the rows are removed' "$((Save-Account $accA @{ ModelIds = '' })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")" '1/0'
    Test-Check '051: PlatformCredentialId is accepted and ignored by an update (the old -1 refusal is retired): RowsAffected 1' (Save-Account $accA @{ PlatformCredentialId = $keyA })[0].Rows[0].RowsAffected 1
    Test-Check '043: an unknown account answers 0 rows and stores no model' "$((Save-Account 999999 @{ ModelIds = "$($m['small'])" })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = 999999")" '0/0'
    # insert with models
    $accB = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7002; IsEnabled = 1; DefaultLanguage = 'en'; KeyMode = 1; PlatformCredentialId = $platformMain; AllowAllUsers = 1; ModelIds = "$haiku,$opus"; DefaultModelId = $haiku; CreatedBy = 900 })[0].Rows[0].Id
Test-Check '051: linking the platform key to account B (insert ignores PlatformCredentialId): RowsAffected 1' (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 8; Id = $accB; CredentialId = $platformMain; CreatedBy = 900 })[0].Rows[0].RowsAffected 1
    Test-Check '043: insert with models stores them with the default' (Invoke-Sql "SELECT STRING_AGG(CONCAT(ModelId, ':', IsDefault), ',') WITHIN GROUP (ORDER BY ModelId) FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accB") ((@(@($haiku, 1), @($opus, 0)) | Sort-Object { $_[0] } | ForEach-Object { "$($_[0]):$($_[1])" }) -join ',')
    Test-Check '043: the insert wrote the Models changed event' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccountEvent WHERE AccountId = $accB AND EventType = N'Models changed'") 1
    $accountsBefore = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccount")
    $bad = @(
        @{ n = 'an unknown model'; p = @{ ModelIds = '999999' }; e = -4 },
        @{ n = 'an inactive model'; p = @{ ModelIds = "$($m['gone'])" }; e = -4 },
        @{ n = 'a default outside the chosen models'; p = @{ ModelIds = "$haiku"; DefaultModelId = $opus }; e = -6 },
        @{ n = 'a default with an empty list'; p = @{ ModelIds = ''; DefaultModelId = $opus }; e = -6 }
    )
    foreach ($case in $bad) {
        $p = @{ ActionId = 1; TenantType = 2; DioceseId = 7001; ParishId = 7011; IsEnabled = 1; KeyMode = 1; PlatformCredentialId = $platformMain; CreatedBy = 900 }
        foreach ($k in $case.p.Keys) { $p[$k] = $case.p[$k] }
        Test-Check "043: insert with $($case.n) answers $($case.e) and adds no account" "$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' $p)[0].Rows[0].Id)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.TenantAiAccount")" "$($case.e)/$accountsBefore"
    }
    Test-Check '043: insert with no models and no platform key is accepted (the models are matched when the key is added)' ((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; DioceseId = 7001; ParishId = 7011; IsEnabled = 1; KeyMode = 2; ModelIds = "$($m['small'])"; CreatedBy = 900 })[0].Rows[0].Id -gt 0) $true
    $accP = [int](Invoke-Sql "SELECT Id FROM AIAssistant.TenantAiAccount WHERE ParishId = 7011")
    # get: the sixth result set
    $get = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $accB }
    Test-Check '043/055: get one returns SEVEN result sets (the seventh, the models of each key, is new in script 055)' $get.Count 7
    Test-Check '043: the models set has ModelId, DisplayName, ModelCode, SizeTier, IsDefault, ProviderId, ProviderName, IsActive, IsStale' ((@('ModelId', 'DisplayName', 'ModelCode', 'SizeTier', 'IsDefault', 'ProviderId', 'ProviderName', 'IsActive', 'IsStale') | Where-Object { $get[5].Columns.Contains($_) }).Count) 9
    Test-Check '043: the models of account B smallest first, the default flagged, none stale (the key is Anthropic)' (($get[5].Rows | ForEach-Object { "$($_.ModelId):$([int]$_.IsDefault):$([int]$_.IsStale)" }) -join ',') "$haiku`:1:0,$opus`:0:0"
    $getA = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $accA }
    Test-Check '043: an account with no stored models has an empty models set ("all")' $getA[5].Rows.Count 0
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault) VALUES ($accA, $haiku, 0), ($accA, $($m['gone']), 0)")
    $getA = Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 4; Id = $accA }
    Test-Check '043: stale (another provider than the key) and inactive models are flagged on read' (($getA[5].Rows | ForEach-Object { "$($_.ModelId):stale=$([int]$_.IsStale):active=$([int]$_.IsActive)" }) -join ',') "$haiku`:stale=1:active=1,$($m['gone']):stale=0:active=0"
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")
    Test-Check '043: the other actions are unchanged: the list (5) and the exists check (6)' "$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 5; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount)/$((Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 6; TenantType = 1; DioceseId = 7001 })[0].Rows[0].Id -eq $accA)" '3/True'
    Test-Throws '043: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 3 } }
    Test-Throws '051: an unknown ActionId (10) throws' { Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 10 } }

    # ---- 6. script 044: usp_Access_Resolve and usp_Access_ResolveAccount -----------------------------------------------------------------------------
    function Resolve-User([int]$diocese, $parish, [int]$user, $requested) { return Invoke-Proc 'AIAssistant.usp_Access_Resolve' @{ DioceseId = $diocese; ParishId = $parish; UserId = $user; RequestedModelId = $requested } }
    $r = (Resolve-User 7001 $null 7101 $null)[0]
    Test-Check '044: account A (client key of P3 Main, "all" models): Ok, the default model is the smallest' "$($r.Rows[0].ReasonCode)/$($r.Rows[0].ModelId -eq $m['small'])/$($r.Rows[0].ModelCode)" '0/True/p3-small'
    Test-Check '044: the new columns: AllowedModelCount, RequestedModelAllowed, ModelDisplayName, ModelSizeTier' "$($r.Rows[0].AllowedModelCount)/$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelDisplayName)/$($r.Rows[0].ModelSizeTier)" '4/True/P3 small/1'
    Test-Check '044: every column of script 011 is still there' ((@('ReasonCode', 'AccountId', 'TenantType', 'AccountDioceseId', 'AccountParishId', 'UserLanguage', 'DefaultLanguage', 'AssistantName', 'Greeting', 'Tone', 'SupportContactTextEn', 'SupportContactTextEs', 'CredentialId', 'KeySource', 'ProviderId', 'ProviderCode', 'ProviderKind', 'BaseUrl', 'ModelId', 'ModelCode', 'IsWarning', 'ConfigVersion') | Where-Object { $r.Columns.Contains($_) }).Count) 22
    Test-Check '044: still two result sets (the row and the budgets)' (Resolve-User 7001 $null 7101 $null).Count 2
    $r = (Resolve-User 7001 $null 7101 $m['large'])[0]
    Test-Check '044: a requested model that is allowed is the resolved model' "$($r.Rows[0].ModelId -eq $m['large'])/$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelCode)/$($r.Rows[0].ModelSizeTier)" 'True/True/p3-large/3'
    $r = (Resolve-User 7001 $null 7101 $haiku)[0]
    Test-Check '044: a model of ANOTHER provider is not allowed: the answer carries the default and RequestedModelAllowed 0' "$($r.Rows[0].ReasonCode)/$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelId -eq $m['small'])" '0/False/True'
    $r = (Resolve-User 7001 $null 7101 $m['gone'])[0]
    Test-Check '044: an inactive model is not allowed' "$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelId -eq $m['small'])" 'False/True'
    $r = (Resolve-User 7001 $null 7101 999999)[0]
    Test-Check '044: an unknown model id is not allowed' "$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].AllowedModelCount)" 'False/4'
    [void](Save-Account $accA @{ ModelIds = "$($m['small']),$($m['medium'])"; DefaultModelId = $m['medium'] })
    $r = (Resolve-User 7001 $null 7101 $null)[0]
    Test-Check '044: with stored models the marked default is the resolved model and the count is the stored set' "$($r.Rows[0].ModelId -eq $m['medium'])/$($r.Rows[0].AllowedModelCount)" 'True/2'
    $r = (Resolve-User 7001 $null 7101 $m['large'])[0]
    Test-Check '044: a model outside the stored models is not allowed (the default answers)' "$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelId -eq $m['medium'])" 'False/True'
    $r = (Resolve-User 7001 $null 7101 $m['small'])[0]
    Test-Check '044: a stored model other than the default can be requested' "$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelId -eq $m['small'])" 'True/True'
    $r = (Resolve-User 7001 7011 7101 $null)[0]
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")
    [void](Invoke-Sql "INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId) VALUES ($accA, $($m['gone']))")
    $r = (Resolve-User 7001 $null 7101 $null)[0]
    Test-Check '044: a restriction whose models are all inactive resolves NoModel (8) with no model' "$($r.Rows[0].ReasonCode)/$($r.Rows[0].ModelId -is [DBNull])/$($r.Rows[0].AllowedModelCount)" '8/True/0'
    [void](Invoke-Sql "DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = $accA")
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 0 WHERE Id = $pMain")
    Test-Check '049: an inactive provider: the account has a key that is not usable -> 5 KeyInvalid (script 044 answered 8)' (Resolve-User 7001 $null 7101 $null)[0].Rows[0].ReasonCode 5
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 1 WHERE Id = $pMain")
    [void](Save-Account $accA @{ AllowAllUsers = 0 })
    Test-Check '044: the user check is unchanged (AllowAllUsers 0 and no allowed row: UserNotAllowed 3)' (Resolve-User 7001 $null 7101 $null)[0].Rows[0].ReasonCode 3
    [void](Save-Account $accA @{ AllowAllUsers = 1 })
    Test-Check '044: no account is still ReasonCode 1 and the new columns are present with their defaults' "$((Resolve-User 99999 $null 7101 $null)[0].Rows[0].ReasonCode)/$((Resolve-User 99999 $null 7101 $null)[0].Rows[0].AllowedModelCount)/$((Resolve-User 99999 $null 7101 $null)[0].Rows[0].RequestedModelAllowed)" '1/0/True'
    $ra = (Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $accA })[0]
    Test-Check '044: resolve account: the default model and the new columns' "$($ra.Rows[0].ReasonCode)/$($ra.Rows[0].ModelId -eq $m['small'])/$($ra.Rows[0].AllowedModelCount)/$($ra.Rows[0].RequestedModelAllowed)/$($ra.Rows[0].ModelDisplayName)/$($ra.Rows[0].ModelSizeTier)" '0/True/4/True/P3 small/1'
    Test-Check '044: resolve account: still two result sets and an unknown account is 1' "$((Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = $accA }).Count)/$((Invoke-Proc 'AIAssistant.usp_Access_ResolveAccount' @{ AccountId = 999999 })[0].Rows[0].ReasonCode)" '2/1'
    # the platform-key account B (Anthropic) needs a budget
    $bud = (Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 1; ScopeType = 3; ScopeId = 7002; CountsKeySource = 1; PeriodType = 1; WarnAtPercent = 80; HardStop = 1; CreatedBy = 900 })[0].Rows[0].Id
    [void](Invoke-Proc 'AIAssistant.usp_TokenBudget_Manage' @{ ActionId = 2; BudgetId = $bud; EntryType = 1; Tokens = 100000; Reference = 'P3-1'; Reason = 'test'; CreatedBy = 900 })
    $r = (Resolve-User 7002 $null 7102 $null)[0]
    Test-Check '044: account B (platform key, models Haiku and Opus, default Haiku): Ok, Haiku, 2 models' "$($r.Rows[0].ReasonCode)/$($r.Rows[0].ModelId -eq $haiku)/$($r.Rows[0].AllowedModelCount)/$($r.Rows[0].KeySource)" '0/True/2/1'
    $r = (Resolve-User 7002 $null 7102 $sonnet)[0]
    Test-Check '044: Sonnet is an Anthropic model but not one of the two stored models: not allowed' "$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelId -eq $haiku)" 'False/True'
    $r = (Resolve-User 7002 $null 7102 $opus)[0]
    Test-Check '044: Opus is allowed' "$($r.Rows[0].RequestedModelAllowed)/$($r.Rows[0].ModelId -eq $opus)/$($r.Rows[0].ModelDisplayName)" 'True/True/Claude Opus 5.5'

    # ---- 7. script 045: usp_Chat_Manage ActionId 8 -----------------------------------------------------------------------------------------------------
    $cm = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accB; CredentialId = $platformMain })[0]
    Test-Check '045: the model list of account B: Id, DisplayName, SizeTier, IsDefault' ((@('Id', 'DisplayName', 'SizeTier', 'IsDefault') | Where-Object { $cm.Columns.Contains($_) }).Count) 4
    Test-Check '045: the two stored models, smallest first, the default flagged' (($cm.Rows | ForEach-Object { "$($_.Id):$([int]$_.IsDefault)" }) -join ',') "$haiku`:1,$opus`:0"
    $cm = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accA; CredentialId = $keyA })[0]
    Test-Check '045: account A with no stored models: every active model of its provider, the default flagged once' "$($cm.Rows.Count)/$(@($cm.Rows | Where-Object { $_.IsDefault }).Count)/$($cm.Rows[0].Id -eq $m['small'])" '4/1/True'
    [void](Save-Account $accA @{ ModelIds = "$($m['large'])"; DefaultModelId = $null })
    $cm = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accA; CredentialId = $keyA })[0]
    Test-Check '045: an account with exactly one allowed model lists one entry, the default' "$($cm.Rows.Count)/$($cm.Rows[0].Id -eq $m['large'])/$($cm.Rows[0].IsDefault)" '1/True/True'
    Test-Check '052: @CredentialId is accepted and ignored (another account key asked for account A): account A still lists its one model' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accA; CredentialId = $platformMain })[0].Rows.Count 1
    Test-Check '052: the list carries ProviderName' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accA })[0].Rows[0].ProviderName 'P3 Main'
    Test-Check '052: an unknown account gives no rows, an unknown (ignored) key changes nothing' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = 999999; CredentialId = $keyA })[0].Rows.Count)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accA; CredentialId = 999999 })[0].Rows.Count)" '0/1'
    # more than 20 models: at most 20 rows, the default is always among them
    $pBig = (Invoke-Proc 'AIAssistant.usp_Provider_Manage' @{ ActionId = 1; Name = 'P3 Big'; Code = 'p3-big'; Kind = 4; BaseUrl = 'https://api.p3big.example.org/v1'; CreatedBy = 900 })[0].Rows[0].Id
    foreach ($i in 1..25) { [void](Invoke-Proc 'AIAssistant.usp_Model_Manage' @{ ActionId = 1; ProviderId = $pBig; ModelCode = ('p3-big-{0:D2}' -f $i); DisplayName = ('P3 Big {0:D2}' -f $i); SizeTier = $(if ($i -eq 25) { 1 } else { 3 }); CreatedBy = 900 }) }
    $accBig = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; DioceseId = 7001; ParishId = 7011; IsEnabled = 1; KeyMode = 2; AllowAllUsers = 1; CreatedBy = 900 })[0].Rows[0].Id
    $accBig = [int](Invoke-Sql "SELECT Id FROM AIAssistant.TenantAiAccount WHERE ParishId = 7011")
    $keyBig = (Invoke-Proc 'AIAssistant.usp_CustomerKey_Add' @{ AccountId = $accBig; ProviderId = $pBig; Label = 'P3 big'; CipherText = [byte[]](1..40); MasterKeyId = 'k1'; Last4 = 'wxyz'; CreatedBy = 900 })[0].Rows[0].Id
    $cm = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accBig; CredentialId = $keyBig })[0]
    Test-Check '045: more than 20 allowed models: at most 20 rows, the default (the one Small model, the 25th) is among them and first' "$($cm.Rows.Count)/$($cm.Rows[0].IsDefault)/$($cm.Rows[0].SizeTier)" '20/True/1'
    Test-Check '045: the model list of a user at the token limit is still readable (it needs no budget)' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 8; AccountId = $accBig; CredentialId = $keyBig })[0].Rows.Count 20
    Test-Check '045: the earlier actions work: start (1), add a message (2), last messages (4), list (5), the daily counts (6, 7)' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $accA; UserId = 7101; Language = 'en'; Title = 't' })[0].Rows[0].Id -gt 0)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $accA; UserId = 7101 })[0].Rows[0].UserCalls)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = 7101 })[0].Rows[0].UserFaqAnswers)" 'True/0/0'
    Test-Throws '045: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 3 } }
    Test-Throws '045: an unknown ActionId (9) throws' { Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 9 } }

    # ---- 8. script 046: the platform key with cipher text ----------------------------------------------------------------------------------------------
    $oldKeys = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE Source = 1")
    Test-Check '046: the unique platform label index exists' (Invoke-Sql "SELECT COUNT(1) FROM sys.indexes WHERE name = N'UX_ApiCredential_Platform_Label' AND is_unique = 1 AND has_filter = 1") 1
    Test-Check '046: the relaxed constraint names the master key id (the check of the script re-run)' (Invoke-Sql "SELECT COUNT(1) FROM sys.check_constraints WHERE name = N'CK_ApiCredential_Value' AND definition LIKE N'%MasterKeyId%'") 1
    $cipher = [byte[]](1..60)
    $pk = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $pMain; Label = 'P3 platform cipher'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'wxyz'; CreatedBy = 900 }
    $pkId = $pk[0].Rows[0].Id
    Test-Check '046: ActionId 7 adds a platform key and returns its id' ($pkId -gt 0) $true
    $row = (Invoke-Rows "SELECT AccountId, Source, KeyRef, MasterKeyId, Last4, Status, DATALENGTH(CipherText) AS Len, ProviderId, CreatedBy FROM AIAssistant.ApiCredential WHERE Id = $pkId").Rows[0]
    Test-Check '046: the row is a platform key: no account, no KeyRef, cipher text, master key id, last four, Active' "$($row.AccountId -is [DBNull])/$($row.Source)/$($row.KeyRef -is [DBNull])/$($row.MasterKeyId)/$($row.Last4)/$($row.Status)/$($row.Len)/$($row.ProviderId -eq $pMain)/$($row.CreatedBy)" 'True/1/True/k1/wxyz/1/60/True/900'
    Test-Check '046: an Added event and an audit row were written, and the audit row holds no cipher text' "$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredentialEvent WHERE CredentialId = $pkId AND EventType = N'Added'")/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'ApiCredential' AND RecordId = N'$pkId' AND AfterJson NOT LIKE N'%CipherText%'")" '1/1'
    Test-Check '046: a duplicate label for the same provider answers -2 and adds nothing' "$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $pMain; Label = 'P3 platform cipher'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'wxyz' })[0].Rows[0].Id)/$(Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE Source = 1") " "-2/$($oldKeys + 1) "
    Test-Check '046: the same label for another provider is fine' ((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $pOther; Label = 'P3 platform cipher'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd' })[0].Rows[0].Id -gt 0) $true
    Test-Check '046: an unknown provider answers -1' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = 999999; Label = 'x'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd' })[0].Rows[0].Id -1
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 0 WHERE Id = $pBig")
    Test-Check '046: an inactive provider answers -1' (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 7; ProviderId = $pBig; Label = 'x'; CipherText = $cipher; MasterKeyId = 'k1'; Last4 = 'abcd' })[0].Rows[0].Id -1
    [void](Invoke-Sql "UPDATE AIAssistant.Provider SET IsActive = 1 WHERE Id = $pBig")
    Test-Throws '046: the constraint refuses a platform key with cipher text and no master key id' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4) VALUES (NULL, $pMain, 1, N'bad1', NULL, 0x0102, NULL, N'abcd')" }
    Test-Throws '046: the constraint refuses a platform key with cipher text and no last four' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4) VALUES (NULL, $pMain, 1, N'bad2', NULL, 0x0102, N'k1', NULL)" }
    Test-Throws '046: the constraint refuses a platform key with BOTH a KeyRef and cipher text' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4) VALUES (NULL, $pMain, 1, N'bad3', N'p3-ref-both', 0x0102, N'k1', N'abcd')" }
    Test-Throws '046: the constraint refuses a platform key with neither' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label) VALUES (NULL, $pMain, 1, N'bad4')" }
    Test-Throws '046: the constraint refuses a platform key that has an account' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, CipherText, MasterKeyId, Last4) VALUES ($accA, $pMain, 1, N'bad5', 0x0102, N'k1', N'abcd')" }
    Test-Throws '046: the client key rule is unchanged: no cipher text is refused' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label) VALUES ($accA, $pMain, 2, N'bad6')" }
    Test-Throws '046: the client key rule is unchanged: no account is refused' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, CipherText) VALUES (NULL, $pMain, 2, N'bad7', 0x0102)" }
    Test-Throws '046: the unique index refuses a duplicate platform label even when the procedure is skipped' { Invoke-Sql "INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, CipherText, MasterKeyId, Last4) VALUES (NULL, $pMain, 1, N'P3 platform cipher', 0x0102, N'k1', N'abcd')" }
    $oldRoute = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 1; ProviderId = $pMain; Source = 1; Label = 'P3 by name'; KeyRef = 'p3-by-name'; CreatedBy = 900 })[0].Rows[0].Id
    Test-Check '046: the old route (ActionId 1, a platform key by KeyRef) still works byte for byte' "$($oldRoute -gt 0)/$((Invoke-Rows "SELECT CASE WHEN CipherText IS NULL AND KeyRef = N'p3-by-name' THEN 1 ELSE 0 END AS Ok FROM AIAssistant.ApiCredential WHERE Id = $oldRoute").Rows[0].Ok)" 'True/1'
    $listP = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 5 })[0]
    Test-Check '046: the platform key list shows the new key with provider, label, last four and status, and no cipher column' "$(@($listP.Rows | Where-Object { $_.Id -eq $pkId }).Count)/$(($listP.Rows | Where-Object { $_.Id -eq $pkId }).Last4)/$(-not $listP.Columns.Contains('CipherText'))" '1/wxyz/True'
    $listAll = (Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 6; Source = 1; PageNumber = 1; PageSize = 50 })[0]
    Test-Check '046: the all-keys list shows it as a platform key (Source 1) with its last four, and returns no cipher text or key reference' "$(($listAll.Rows | Where-Object { $_.Id -eq $pkId }).Source)/$(($listAll.Rows | Where-Object { $_.Id -eq $pkId }).Last4)/$(-not $listAll.Columns.Contains('CipherText'))/$(-not $listAll.Columns.Contains('KeyRef'))" '1/wxyz/True/True'
    $use = Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 4; Id = $pkId }
    Test-Check '046: get for use (ActionId 4) returns the cipher text, the master key id and no KeyRef, for the service' "$($use[0].Rows[0].CipherText.Length)/$($use[0].Rows[0].MasterKeyId)/$($use[0].Rows[0].KeyRef -is [DBNull])/$($use[0].Rows[0].Source)/$($use[0].Rows[0].ProviderKind)" '60/k1/True/1/4'
    Test-Check '046: the status change works for it (staff disable, then enable)' "$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $pkId; Status = 3; IsTest = 0; UpdatedBy = 900 })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $pkId")/$((Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 2; Id = $pkId; Status = 1; IsTest = 0; UpdatedBy = 900 })[0].Rows[0].RowsAffected)/$(Invoke-Sql "SELECT Status FROM AIAssistant.ApiCredential WHERE Id = $pkId")" '1/3/1/1'
    # a customer can use it as its platform key
    $accC = (Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = 7002; IsEnabled = 1; KeyMode = 1 ; CreatedBy = 900 })[0].Rows[0].Id
    Test-Check '046: a second account for the diocese is refused (-3), as before' $accC -3
    [void](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 8; Id = $accB; CredentialId = $pkId; CreatedBy = 900 })
    [void](Save-Account $accB @{ ModelIds = "$($m['small']),$($m['large'])"; DefaultModelId = $m['large'] })
    $r = (Resolve-User 7002 $null 7102 $null)[0]
    Test-Check '046: an account whose platform key is the cipher key (P3 Main) resolves Ok, source 1, with its stored models and the marked default' "$($r.Rows[0].ReasonCode)/$($r.Rows[0].KeySource)/$($r.Rows[0].CredentialId -eq $pkId)/$($r.Rows[0].ModelId -eq $m['large'])/$($r.Rows[0].ProviderKind)" '0/1/True/True/4'
    Test-Throws '046: ActionId 3 is still reserved' { Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 3 } }
    Test-Throws '046/053: an unknown ActionId (9; 8 is the key update of script 053) throws' { Invoke-Proc 'AIAssistant.usp_ApiCredential_Manage' @{ ActionId = 9 } }
}
finally {
    # ---- clean up everything this harness created, so the other harnesses run after it ------------------------------------------------------------------
    foreach ($table in 'TenantAiAccountKey', 'TokenLedger', 'AssistantRequest', 'ConversationMessage', 'Conversation', 'ApiCredentialEvent', 'ApiCredentialModel', 'TenantAiAccountEvent', 'TenantAiAccountModel', 'TenantAiUserAccess',
                       'TenantConsent', 'TokenBudget', 'ConfigAuditLog') { try { [void](Invoke-Sql "DELETE FROM AIAssistant.$table") } catch { } }
    try { [void](Invoke-Sql "UPDATE AIAssistant.TenantAiAccount SET PlatformCredentialId = NULL") } catch { }
    foreach ($statement in @("DELETE FROM AIAssistant.ApiCredential", "DELETE FROM AIAssistant.TenantAiAccount",
            "DELETE FROM AIAssistant.TokenWeight WHERE ModelId IN (SELECT Id FROM AIAssistant.Model WHERE ModelCode LIKE N'p3-%')", "DELETE FROM AIAssistant.Model WHERE ModelCode LIKE N'p3-%'",
            "DELETE FROM AIAssistant.Provider WHERE Code LIKE N'p3-%'", "UPDATE AIAssistant.Setting SET SettingValue = N'claude-haiku-5-5' WHERE SettingKey = N'DefaultModelCode'",
            "DELETE FROM dbo.UserDetails WHERE Id IN (7101, 7102)", "DELETE FROM dbo.Parish WHERE Id = 7011", "DELETE FROM dbo.Diocese WHERE Id IN (7001, 7002)")) { try { [void](Invoke-Sql $statement) } catch { } }
}

Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
$connection.Close()
if ($script:failures -gt 0) { exit 1 }
