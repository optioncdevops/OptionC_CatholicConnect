# AI Settings (script 073): behaviour checks of AIAssistant.SettingOverride, AIAssistant.usp_SettingOverride_Manage (ActionIds 1 to 4, the unknown action) and the AI Settings menu row (ParishAcutis.ModuleFeature id 27 and its
# Read/Write right for role 1), against a SCRATCH database.
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, apply Source/Database/AIAssistant/001 and 013 (and the other scripts you need) and then 073 with
#                sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aiassistant_scratch -i <script>   (run every script twice; this harness proves the second run changed nothing).
# Run:           powershell -NoProfile -File db-test-settings.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY: it refuses any database whose name does not end in "_scratch"; it empties AIAssistant.SettingOverride and its ConfigAuditLog rows before and after, and for the menu guard it sets the route of row 27 to another value, runs script 073
# (it must refuse) and puts the route back.
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0

function Invoke-Sql([string]$Text) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Text
    $command.CommandTimeout = 120
    return $command.ExecuteScalar()
}

function Invoke-Manage([int]$ActionId, [string]$Code = $null, [string]$Json = $null, $UserId = $null) {
    $command = $connection.CreateCommand()
    $command.CommandType = [System.Data.CommandType]::StoredProcedure
    $command.CommandText = 'AIAssistant.usp_SettingOverride_Manage'
    [void]$command.Parameters.AddWithValue('@ActionId', $ActionId)
    if ($null -ne $Code) { [void]$command.Parameters.AddWithValue('@Code', $Code) }
    if ($null -ne $Json) { [void]$command.Parameters.AddWithValue('@SettingsJson', $Json) }
    if ($null -ne $UserId) { [void]$command.Parameters.AddWithValue('@UserId', $UserId) }
    $table = New-Object System.Data.DataTable
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command
    [void]$adapter.Fill($table)
    return , $table
}

function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red }
    else { Write-Host "ok    $Name" }
}

function Test-Throws([string]$Name, [scriptblock]$Action, [string]$Fragment) {
    $script:checks++
    try { & $Action | Out-Null; $script:failures++; Write-Host "FAIL  $Name  expected an error, none was raised" -ForegroundColor Red }
    catch {
        if ($_.Exception.ToString() -like "*$Fragment*") { Write-Host "ok    $Name" }
        else { $script:failures++; Write-Host "FAIL  $Name  expected [$Fragment] got [$($_.Exception.Message)]" -ForegroundColor Red }
    }
}

[void](Invoke-Sql "DELETE FROM AIAssistant.SettingOverride; DELETE FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride'")
$auditBefore = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride'")
$versionBefore = [int](Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1")

# ---- the table ----------------------------------------------------------------------------------------------------------------------------------------------
Test-Check 'table: columns Code varchar(60), Value nvarchar(1000), UpdatedBy int NULL, UpdatedAt datetime2' (Invoke-Sql "SELECT STRING_AGG(CONCAT(c.name, ':', t.name, ':', CASE WHEN t.name = 'nvarchar' THEN c.max_length / 2 ELSE c.max_length END, ':', c.is_nullable), ',') WITHIN GROUP (ORDER BY c.column_id) FROM sys.columns AS c INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'AIAssistant.SettingOverride')") 'Code:varchar:60:0,Value:nvarchar:1000:0,UpdatedBy:int:4:1,UpdatedAt:datetime2:8:0'
Test-Check 'table: the primary key is Code' (Invoke-Sql "SELECT STRING_AGG(c.name, ',') FROM sys.indexes AS i INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id WHERE i.object_id = OBJECT_ID(N'AIAssistant.SettingOverride') AND i.is_primary_key = 1") 'Code'
Test-Check 'table: AIAssistant.Setting (script 001) is untouched (still has SettingKey)' (Invoke-Sql "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.Setting') AND name = N'SettingKey'") 1

# ---- ActionId 1 (empty), 2 (save) ---------------------------------------------------------------------------------------------------------------------------
Test-Check 'ActionId 1: no row when nothing is overridden' (Invoke-Manage 1).Rows.Count 0
$saved = Invoke-Manage 2 -Json '[{"code":"MaxOutputTokens","value":"2048"},{"code":"ConciseAnswers","value":"false"},{"code":"FaqSimilarityThreshold","value":"0.9"}]' -UserId 7
Test-Check 'ActionId 2: three codes saved (RowsAffected 3)' $saved.Rows[0].RowsAffected 3
$list = Invoke-Manage 1
Test-Check 'ActionId 1: three rows by Code' (($list.Rows | ForEach-Object { $_.Code }) -join ',') 'ConciseAnswers,FaqSimilarityThreshold,MaxOutputTokens'
Test-Check 'ActionId 1: the value is kept as text' (($list.Rows | Where-Object { $_.Code -eq 'MaxOutputTokens' }).Value) '2048'
Test-Check 'ActionId 2: UpdatedBy is the user passed' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.SettingOverride WHERE Code = N'MaxOutputTokens'") 7
Test-Check 'ActionId 2: three Insert audit rows' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride' AND ActionName = N'Insert'") ($auditBefore + 3)
Test-Check 'ActionId 2: ConfigVersion bumped (at least once; another harness may bump it on the same database)' ((Invoke-Sql "SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1") -gt $versionBefore) $true

# ---- upsert: one changed, one unchanged, one new ------------------------------------------------------------------------------------------------------------
$saved = Invoke-Manage 2 -Json '[{"code":"MaxOutputTokens","value":"4096"},{"code":"ConciseAnswers","value":"false"},{"code":"HistoryMessages","value":"8"}]' -UserId 9
Test-Check 'upsert: RowsAffected counts the items sent (3)' $saved.Rows[0].RowsAffected 3
Test-Check 'upsert: four rows (no duplicate)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride") 4
Test-Check 'upsert: the changed value is new' (Invoke-Sql "SELECT Value FROM AIAssistant.SettingOverride WHERE Code = N'MaxOutputTokens'") '4096'
Test-Check 'upsert: the changed row has the new user' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.SettingOverride WHERE Code = N'MaxOutputTokens'") 9
Test-Check 'upsert: the unchanged row keeps its first user (no write)' (Invoke-Sql "SELECT UpdatedBy FROM AIAssistant.SettingOverride WHERE Code = N'ConciseAnswers'") 7
Test-Check 'upsert: one Update audit row with the before and after value' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride' AND ActionName = N'Update' AND RecordId = N'MaxOutputTokens' AND BeforeJson LIKE N'%2048%' AND AfterJson LIKE N'%4096%'") 1
Test-Check 'upsert: no audit row for the unchanged code' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride' AND ActionName = N'Update' AND RecordId = N'ConciseAnswers'") 0

# ---- the whole save fails together --------------------------------------------------------------------------------------------------------------------------
$countBefore = [int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride")
$longValue = 'x' * 1001
Test-Throws 'ActionId 2: a value too long for the column fails the whole call' { Invoke-Manage 2 -Json ('[{"code":"HistoryMaxChars","value":"5000"},{"code":"ModelCallsPerAccountPerDay","value":"' + $longValue + '"}]') -UserId 7 } 'at most 1000'
Test-Check 'ActionId 2: nothing of the failed call was saved (one transaction)' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride WHERE Code = N'HistoryMaxChars'") 0
Test-Check 'ActionId 2: the row count is unchanged after the failed call' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride") $countBefore
Test-Throws 'ActionId 2: text that is not JSON is refused' { Invoke-Manage 2 -Json 'not json' } 'JSON array'
Test-Throws 'ActionId 2: an item with no value is refused' { Invoke-Manage 2 -Json '[{"code":"HistoryMessages"}]' } 'needs a code and a value'
Test-Throws 'ActionId 2: a code over 60 characters is refused' { Invoke-Manage 2 -Json ('[{"code":"' + ('C' * 61) + '","value":"1"}]') } 'at most 60'
Test-Throws 'ActionId 2: a duplicate code is refused' { Invoke-Manage 2 -Json '[{"code":"HistoryMessages","value":"2"},{"code":"HistoryMessages","value":"4"}]' } 'PRIMARY KEY'
Test-Check 'ActionId 2: an empty array saves nothing (RowsAffected 0)' (Invoke-Manage 2 -Json '[]' -UserId 7).Rows[0].RowsAffected 0

# ---- ActionId 3: reset one ----------------------------------------------------------------------------------------------------------------------------------
Test-Check 'ActionId 3: removes one row (RowsAffected 1)' (Invoke-Manage 3 -Code 'HistoryMessages' -UserId 7).Rows[0].RowsAffected 1
Test-Check 'ActionId 3: the row is gone' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride WHERE Code = N'HistoryMessages'") 0
Test-Check 'ActionId 3: a code with no row answers 0' (Invoke-Manage 3 -Code 'HistoryMessages' -UserId 7).Rows[0].RowsAffected 0
Test-Check 'ActionId 3: the other rows stay' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride") 3
Test-Check 'ActionId 3: a Delete audit row with the removed value' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride' AND ActionName = N'Delete' AND RecordId = N'HistoryMessages' AND BeforeJson LIKE N'%8%'") 1

# ---- ActionId 4: reset all ----------------------------------------------------------------------------------------------------------------------------------
Test-Check 'ActionId 4: removes every row (RowsAffected 3)' (Invoke-Manage 4 -UserId 7).Rows[0].RowsAffected 3
Test-Check 'ActionId 4: the table is empty' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.SettingOverride") 0
Test-Check 'ActionId 4: a second reset answers 0' (Invoke-Manage 4 -UserId 7).Rows[0].RowsAffected 0

# ---- the unknown action -------------------------------------------------------------------------------------------------------------------------------------
Test-Throws 'ActionId 5 is unknown and throws' { Invoke-Manage 5 } 'Unknown ActionId'
Test-Throws 'ActionId 0 is unknown and throws' { Invoke-Manage 0 } 'Unknown ActionId'

# ---- script 073: the menu row -------------------------------------------------------------------------------------------------------------------------------
Test-Check '073: AI Settings row under the AI Integration group (parent, kind, route, icon, sort order, title)' (Invoke-Sql "SELECT CONCAT(ParentId, '|', Kind, '|', RoutePath, '|', Icon, '|', SortOrder, '|', Title) FROM ParishAcutis.ModuleFeature WHERE Id = 27") '19|2|/ai-settings|Settings|8|AI Settings'
Test-Check '073: exactly one row for the route (a second run adds none)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleFeature WHERE RoutePath = N'/ai-settings'") 1
Test-Check '073: role 1 has Read/Write on 27' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId = 27 AND AccessRight = 1") 1
Test-Check '073: exactly one right row for the feature (a second run adds none)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE FeatureId = 27") 1
Test-Check '073: the rows of 013, 027 and 030 are untouched (ids 20 to 26 still there)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleFeature WHERE ParentId = 19 AND Id BETWEEN 20 AND 26") 7

# ---- the guard: a different menu already on id 27 stops the script and changes nothing ---------------------------------------------------------------------
[void](Invoke-Sql "UPDATE ParishAcutis.ModuleFeature SET RoutePath = N'/other-page' WHERE Id = 27")
$scriptPath = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant\073_AIAssistant_SettingOverride.sql'
$output = & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $scriptPath 2>&1 | Out-String
Test-Check '073 guard: a run over another route on id 27 fails (exit code 1) with the message' ($LASTEXITCODE -ne 0 -and $output -like '*already holds another menu*') $true
Test-Check '073 guard: the other route is left as it was' (Invoke-Sql "SELECT RoutePath FROM ParishAcutis.ModuleFeature WHERE Id = 27") '/other-page'
[void](Invoke-Sql "UPDATE ParishAcutis.ModuleFeature SET RoutePath = N'/ai-settings' WHERE Id = 27")
Test-Check 'restored: the AI Settings route is back' (Invoke-Sql "SELECT RoutePath FROM ParishAcutis.ModuleFeature WHERE Id = 27") '/ai-settings'

[void](Invoke-Sql "DELETE FROM AIAssistant.SettingOverride; DELETE FROM AIAssistant.ConfigAuditLog WHERE TableName = N'SettingOverride'")
$connection.Close()
Write-Host ""
Write-Host "$($script:checks - $script:failures) of $($script:checks) checks passed, $($script:failures) failed."
if ($script:failures -gt 0) { exit 1 }
